using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Networking;
using UnityEngine.UI;
using LestingCraft.Networking;
using LestingCraft.Gameplay;
using LestingCraft.Presentation;
using LestingCraft.World;

namespace LestingCraft.Runtime
{
    [Serializable] class NetworkConfig { public string endpoint; }
    [Serializable] class CreateRoomRequest { public string ownerKey; public int seed, version = 1, rulesVersion = GameRules.Version, mode; }

    /// <summary>
    /// Game hub: bootstrap, the PLAY/EXIT main menu (the only UI left after the
    /// foundation cleanup), world/session lifecycle and the room-client protocol.
    /// Story, space flight, realms, bosses and the old HUD/market systems that used
    /// to hang off this class were removed; multiplayer (LAN + published rooms)
    /// lives in PrototypeGame.Multiplayer.cs and stays reachable from code/tests.
    /// </summary>
    public sealed partial class PrototypeGame : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() { if (!FindAnyObjectByType<PrototypeGame>()) new GameObject("LestingCraft").AddComponent<PrototypeGame>(); }

        readonly Dictionary<string, GameObject> avatars = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Vector3> targets = new Dictionary<string, Vector3>();
        string endpoint = "", code = "", playerName = "Player", seedText = "2506", status = "", selfId = "", lastError = "";
        int selectedMode; SessionSave resumeSave;
        bool paused = true, busy, online, leaving, saveAcknowledged;
        VoxelWorld world; FirstPersonController player; RoomClient client; GameHud hud;
        long revision; float lastPosition, previousYaw, lastHeartbeat; Vector3 previousPosition; bool sentPosition; int previousEquipment;
        Material avatarMaterial;
        NetPacket pendingWelcome;
        Canvas menuCanvas; Transform menuCameraRig;

        public SurvivalSession Session { get; private set; }
        public bool InWorld => world;
        public bool WorldReady => world && world.Ready;
        public int ChunkCount => world ? world.LoadedChunks : 0;
        public bool Paused => paused;
        public bool Online => online;
        public string LocalPeerId => selfId;
        public bool IsSurfacePreview => false;
        public bool StoryLocked => false;
        public bool HasSave => LocalSave.Exists;
        public int SelectedMode { get => selectedMode; set => selectedMode = Mathf.Clamp(value, 0, 2); }
        public bool InLobby { get; private set; }
        public bool IsHost { get; private set; }
        public string HostId { get; private set; }
        public int LobbyRevision { get; private set; }
        public NetPlayer[] LobbyPlayers { get; private set; } = Array.Empty<NetPlayer>();

        // Generic room-client send. The name is historical (it used to carry story
        // packets); the wire protocol itself is unchanged for the kept packet types.
        public void SendStory(NetPacket p) { if (client && client.Connected) client.Send(p); }
        public void SendAnimalHit(string animal, int weapon, int requestId) { if (client && client.Connected) client.Send(new NetPacket { type = "animal_hit", animal = animal, weapon = weapon, requestId = requestId }); }
        public void SendSave(PlayerSave save, bool force = false)
        {
            if (client && client.Connected) client.Send(new NetPacket { type = "state", save = save, force = force });
        }

        string PlayerKey()
        {
            string key = PlayerPrefs.GetString("LC.PlayerKey", "");
            if (key.Length != 32) { key = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("LC.PlayerKey", key); PlayerPrefs.Save(); }
            return key;
        }

        void ApplyLobby(NetPacket p) { HostId = p.hostId; IsHost = HostId == selfId; LobbyPlayers = p.players ?? Array.Empty<NetPlayer>(); LobbyRevision++; }
        void Fail(string message) { status = message; lastError = message; busy = false; }

        // ------------------------------------------------------------------ menu

        void BuildMainMenu()
        {
            var font = Resources.Load<Font>("UI/Manrope") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            menuCanvas = new GameObject("MainMenu").AddComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            menuCanvas.sortingOrder = 100;
            var scaler = menuCanvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            menuCanvas.gameObject.AddComponent<GraphicRaycaster>();
            if (!FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); // StandaloneInputModule reads legacy Input.mousePosition, which throws under InputSystem-only handling

            var root = new GameObject("MenuRoot");
            root.transform.SetParent(menuCanvas.transform, false);
            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.07f, 0.10f, 0.45f);
            Stretch(bg.rectTransform);

            var title = MakeLabel(root.transform, "LESTINGCRAFT", font, 84, new Color(0.96f, 0.98f, 1f));
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.62f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            title.rectTransform.anchoredPosition = new Vector2(0, 0);
            title.rectTransform.sizeDelta = new Vector2(1100, 130);

            var subtitle = MakeLabel(root.transform, "NEW ERA", font, 30, new Color(0.72f, 0.82f, 0.92f));
            subtitle.rectTransform.anchorMin = new Vector2(0.5f, 0.62f);
            subtitle.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            subtitle.rectTransform.anchoredPosition = new Vector2(0, -78);
            subtitle.rectTransform.sizeDelta = new Vector2(700, 48);

            MakeButton(root.transform, "PLAY", font, new Vector2(0.5f, 0.42f), new Vector2(0, 46), () => PlayOffline());
            MakeButton(root.transform, "EXIT", font, new Vector2(0.5f, 0.42f), new Vector2(0, -58), QuitGame);
        }

        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }

        static Text MakeLabel(Transform parent, string text, Font font, int size, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }

        static Button MakeButton(Transform parent, string text, Font font, Vector2 anchor, Vector2 offset, Action onClick)
        {
            var go = new GameObject("Button_" + text);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset; rt.sizeDelta = new Vector2(420, 84);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.10f, 0.16f, 0.22f, 0.88f);
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(0.75f, 0.85f, 0.95f);
            colors.pressedColor = new Color(0.55f, 0.65f, 0.78f); colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());
            var label = MakeLabel(go.transform, text, font, 40, new Color(0.97f, 0.99f, 1f));
            Stretch(label.rectTransform);
            return btn;
        }

        void ShowMenu(bool show)
        {
            if (menuCanvas) menuCanvas.gameObject.SetActive(show);
            if (show && menuCameraRig && Camera.main)
            {
                Camera.main.transform.SetParent(menuCameraRig.transform, false);
                Camera.main.transform.localPosition = Vector3.zero;
                Camera.main.transform.localRotation = Quaternion.identity;
                Camera.main.clearFlags = CameraClearFlags.Skybox;
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // --------------------------------------------------------------- lifecycle

        public void PlayOffline()
        {
            if (world || busy) return;
            bool smoke = Array.IndexOf(Environment.GetCommandLineArgs(), "-lc-smoke-test") >= 0
                      || Array.IndexOf(Environment.GetCommandLineArgs(), "-lc-showcase") >= 0;
            resumeSave = !smoke && LocalSave.Exists ? LocalSave.Load() : null;
            int seed = smoke ? 2506 : (resumeSave != null ? resumeSave.seed : Guid.NewGuid().GetHashCode());
            selectedMode = resumeSave != null ? Mathf.Clamp(resumeSave.mode, 0, 2) : 0;
            StartWorld(seed, false, null, resumeSave != null ? resumeSave.clock : 420);
        }

        public void ContinueOffline() { PlayOffline(); }

        void StartWorld(int seed, bool multiplayer, PlayerSave savedPlayer = null, double clock = 420)
        {
            ShowMenu(false);
            world = new GameObject("World").AddComponent<VoxelWorld>();
            online = multiplayer;
            world.Initialize(seed, multiplayer);

            var camera = Camera.main;
            camera.backgroundColor = new Color(.42f, .66f, .78f);
            RenderSettings.fogColor = camera.backgroundColor;
            var obj = new GameObject("Player");
            obj.transform.position = FindSpawn(seed);
            var controller = obj.AddComponent<CharacterController>();
            PlayerCapsule.Configure(controller);
            player = obj.AddComponent<FirstPersonController>();
            player.World = world; player.Game = this; player.Camera = camera;
            camera.transform.SetParent(obj.transform, false);
            camera.transform.localPosition = new Vector3(0, PlayerCapsule.EyeHeight, 0);
            camera.nearClipPlane = .05f; camera.farClipPlane = 256;
            seedText = seed.ToString();
            WorldAtmosphere.Configure(camera, resumeSave != null ? resumeSave.clock : clock);
            obj.AddComponent<FirstPersonHands>().Initialize(player, camera);
            world.Player = obj.transform;
            paused = false; SetCursor(true); busy = false; status = "Генерируется мир…"; lastError = "";

            var sessionObject = new GameObject("Survival and weather");
            sessionObject.transform.SetParent(world.transform, false);
            Session = sessionObject.AddComponent<SurvivalSession>();
            Session.Initialize(this, world, player, selectedMode, savedPlayer, resumeSave, clock);
            resumeSave = null;
            obj.AddComponent<LocalPlayerAppearance>().Initialize(this);
            if (hud) Destroy(hud.gameObject);
            var hudObject = new GameObject("GameHud");
            hud = hudObject.AddComponent<GameHud>();
            hud.Attach(this, Session);

            if (Session.Vitals.dead || Session.Data.campaign.runEnded)
            {
                if (Session.Data.campaign.runEnded) StartCoroutine(RunEndedReturnToMenu());
            }
        }

        IEnumerator RunEndedReturnToMenu()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            ReturnToMenu();
        }

        public void HandlePlayerDeath()
        {
            if (Session && Session.Data != null && Session.Data.campaign.runEnded)
            {
                StartCoroutine(RunEndedReturnToMenu());
                return;
            }
            StartCoroutine(RespawnAfterDeath());
        }

        IEnumerator RespawnAfterDeath()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if (Session && Session.Vitals.dead) Session.Respawn();
            if (world) { paused = false; SetCursor(true); }
        }

        public void ReturnToMenu() { if (!leaving) StartCoroutine(LeaveAfterCheckpoint()); }

        IEnumerator LeaveAfterCheckpoint()
        {
            leaving = true; paused = true; SetCursor(false);
            if (online && client && client.Connected && Session && !Session.ServerRunEnded)
            {
                saveAcknowledged = false; SendSave(Session.Data.player, true);
                float deadline = Time.unscaledTime + 2;
                while (!saveAcknowledged && Time.unscaledTime < deadline) yield return null;
                if (!saveAcknowledged) Debug.LogWarning("Exit checkpoint not acknowledged; last periodic save is retained");
            }
            Leave(); leaving = false;
        }

        void Leave()
        {
            InLobby = false; IsHost = false; pendingWelcome = null; LobbyPlayers = Array.Empty<NetPlayer>();
            if (Session && !online) Session.Checkpoint();
            Session = null;
            if (client) Destroy(client.gameObject);
            foreach (var a in avatars.Values) if (a) Destroy(a);
            avatars.Clear(); targets.Clear();
            var camera = Camera.main;
            if (camera) { camera.transform.SetParent(null); camera.clearFlags = CameraClearFlags.SolidColor; }
            if (player) { player.transform.SetParent(null); var hands = player.GetComponent<FirstPersonHands>(); if (hands) hands.Release(); Destroy(player.gameObject); }
            if (world) Destroy(world.gameObject);
            client = null; world = null; player = null;
            online = false; busy = false; paused = true; SetCursor(false); status = ""; lastError = "";
            WorldAtmosphere.Clear();
            ShowMenu(true);
        }

        void Awake()
        {
            Debug.Log("[Presentation] Bootstrap started");
            var config = Resources.Load<TextAsset>("NetworkConfig");
            if (config) endpoint = JsonUtility.FromJson<NetworkConfig>(config.text).endpoint;
            Application.targetFrameRate = 60;
            VisualSettings.Load();
            gameObject.AddComponent<VisualCapture>();
            var pipeline = Resources.Load<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Generated/HighDefinition");
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            Debug.Log("[Presentation] Pipeline configured");

            var camera = new GameObject("Menu Camera").AddComponent<Camera>();
            camera.backgroundColor = new Color(.24f, .64f, .92f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();
            menuCameraRig = new GameObject("MenuCameraRig").transform;
            menuCameraRig.position = new Vector3(18f, 64f, 18f);
            menuCameraRig.rotation = Quaternion.Euler(18f, -135f, 0f);
            camera.transform.SetParent(menuCameraRig, false);
            WorldAtmosphere.Configure(camera, 420);
            SetCursor(false);
            BuildMainMenu();
            VisualSettings.Current.Apply();
            GameAudio.Ensure(transform);
            Debug.Log("[Presentation] Interface ready");
        }

        void SetCursor(bool locked)
        {
            if (Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = false;
                if (player) player.Active = locked;
                return;
            }
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            if (player) player.Active = locked;
        }

        public bool InventoryOpen=>hud&&hud.Open;

        internal void OnHudInventoryChanged(bool open){ if(InWorld&&!paused) SetCursor(!open); }

        public void TogglePause()
        {
            if (InventoryOpen) { hud.SetOpen(false); return; }
            if (!world || Session && (Session.Vitals.dead || Session.Data.campaign.runEnded)) return;
            paused = !paused; SetCursor(!paused);
        }

        public void QuickSetGameMode(GameMode targetGm)
        {
            if (online || !Session) return;
            Session.SetGameMode(targetGm);
            Session.Notice = "Режим изменён";
        }

        public bool QuickToggleFlight()
        {
            if (!player || !Session || !Session.Creative) return false;
            bool ok = player.ToggleCreativeFlight();
            return ok;
        }

        public void RequestEdit(Vector3Int cell, ushort block)
        {
            if (!world || !world.CanAcceptEdit(cell)) { Fail("Достигнут лимит изменений мира"); if (Session) Session.RejectEdit(lastError); return; }
            if (online)
            {
                if (client && client.Connected) client.Send(new NetPacket { type = "edit", x = cell.x, y = cell.y, z = cell.z, block = block });
                else { Fail("Нет соединения: изменения заблокированы"); if (Session) Session.RejectEdit(lastError); }
            }
            else { world.Edit(cell.x, cell.y, cell.z, block); if (Session) Session.ConfirmEdit(cell); }
        }

        public void NotifyBlockPlaced(Vector3Int cell, ushort placedId)
        {
            // Saplings/fluids are handled by LivingSimulation.Wake via SurvivalSession.Edited;
            // no portal-ritual hooks remain in the single-world build.
        }

        public void UseBed(Vector3Int cell)
        {
            if (!Session || !world || !player) return;
            Session.Data.player.hasBedRespawn = true;
            Session.Data.player.bedX = cell.x;
            Session.Data.player.bedY = cell.y;
            Session.Data.player.bedZ = cell.z;
            player.SetCheckpoint(new Vector3(cell.x + 0.5f, cell.y + 1.15f, cell.z + 0.5f));
            double hour = (Session.Data.clock / 60.0) % 24.0;
            bool night = hour >= 18.5 || hour <= 5.5;
            if (night)
            {
                double dayStart = Math.Floor(Session.Data.clock / 1440.0) * 1440.0;
                Session.Data.clock = dayStart + 1440.0 + 360.0; // next dawn (06:00)
                Session.Vitals.stamina = 100;
                Session.Notice = "Вы выспались. Точка возрождения у кровати.";
            }
            else Session.Notice = "Точка возрождения установлена у кровати! Спать можно после заката (18:30–05:30).";
            Session.Checkpoint();
        }

        // ------------------------------------------------------------------ rooms

        public void CreateRoom() { if (!busy) StartCoroutine(CreateRoomRoutine()); }
        public void JoinRoom() { if (!busy) JoinRoomInternal(); }

        IEnumerator CreateRoomRoutine()
        {
            if (!ValidateEndpoint()) yield break;
            int seed = Guid.NewGuid().GetHashCode(); seedText = seed.ToString();
            busy = true; lastError = ""; status = "Создаю комнату…";
            using (var request = new UnityWebRequest(endpoint.TrimEnd('/') + "/api/rooms", "POST"))
            {
                var body = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new CreateRoomRequest { ownerKey = PlayerKey(), seed = seed, mode = selectedMode }));
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 20;
                yield return request.SendWebRequest(); busy = false;
                if (request.result != UnityWebRequest.Result.Success) { Fail("Комната не создана: " + request.responseCode + " " + request.error); yield break; }
                var result = JsonUtility.FromJson<NetPacket>(request.downloadHandler.text);
                code = result.code; JoinRoomInternal();
            }
        }

        bool ValidateEndpoint()
        {
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http")) { Fail("Укажи https:// адрес сервера"); return false; }
#if UNITY_WEBGL && !UNITY_EDITOR
            if (uri.Scheme != "https") { Fail("Для браузерного билда нужен HTTPS-сервер"); return false; }
#endif
            return true;
        }

        void JoinRoomInternal()
        {
            if (world) return;
            if (!ValidateEndpoint()) return;
            if (code.Trim().Length != 32) { Fail("Код комнаты — 32 символа"); return; }
            busy = true; lastError = ""; status = "Подключение…"; revision = 0; sentPosition = false;
            if (client) Destroy(client.gameObject);
            client = new GameObject("LestingCraftNetwork").AddComponent<RoomClient>();
            client.Message += HandleMessage;
            client.Status += s => { if (s == "@closed" || s != "@open") { if (s != "@open") Fail(s == "@closed" ? "Соединение закрыто" : s); } };
            string key = PlayerKey();
            client.Connect(endpoint, code, string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName, key);
        }

        void HandleMessage(NetPacket packet)
        {
            if (packet == null) return;
            if (Session && packet.clock > 0) Session.Data.clock = packet.clock;
            switch (packet.type)
            {
                case "welcome":
                    if (world)
                    {
                        revision = packet.rev;
                        if (packet.edits != null) foreach (var edit in packet.edits) world.Edit(edit.x, edit.y, edit.z, (ushort)edit.block);
                        if (Session) { Session.Living.Apply(packet); Session.Animals.Apply(packet); }
                        if (packet.players != null) foreach (var peer in packet.players) SetAvatar(peer);
                        break;
                    }
                    if (packet.version != TerrainGenerator.Version) { Fail("Несовместимая версия генератора"); Destroy(client.gameObject); busy = false; return; }
                    if (!GameRules.AcceptsRoom(packet.rulesVersion, packet.serverRulesVersion)) { Fail("Несовместимые правила комнаты. Обновите сервер"); Destroy(client.gameObject); return; }
                    selectedMode = packet.mode; selfId = packet.id; IsHost = packet.host; pendingWelcome = packet;
                    if (packet.lobby && !packet.started) { online = true; busy = false; InLobby = true; break; }
                    BeginNetworkWorld(packet); break;
                case "lobby": ApplyLobby(packet); break;
                case "lobby_start":
                    ApplyLobby(packet);
                    if (InLobby && pendingWelcome != null) { InLobby = false; if (packet.clock > 0) pendingWelcome.clock = packet.clock; BeginNetworkWorld(packet.type == "lobby_start" ? pendingWelcome : packet); }
                    break;
                case "edit":
                    if (world && packet.rev > revision)
                    {
                        revision = packet.rev;
                        world.Edit((int)packet.x, (int)packet.y, (int)packet.z, (ushort)packet.block);
                        if (Session) Session.Living.Apply(packet);
                        if (packet.id == selfId && Session) Session.ConfirmEdit(new Vector3Int((int)packet.x, (int)packet.y, (int)packet.z));
                    }
                    break;
                case "living_saved": case "living": if (Session) Session.Living.Apply(packet); break;
                case "animal_hit": if (Session) Session.Animals.Apply(packet); break;
                case "player":
                    if (Session) Session.Living.Apply(packet);
                    if (Session) Session.Animals.Apply(packet);
                    SetAvatar(new NetPlayer { id = packet.id, name = packet.name, x = packet.x, y = packet.y, z = packet.z, yaw = packet.yaw, offhand = packet.offhand, weapon = packet.weapon, equipment = packet.equipment });
                    break;
                case "leave":
                    if (avatars.TryGetValue(packet.id, out var avatar)) Destroy(avatar);
                    avatars.Remove(packet.id); targets.Remove(packet.id);
                    break;
                case "state_saved":
                    if (packet.id == selfId) saveAcknowledged = true;
                    if (Session && packet.campaign != null) Session.Data.campaign = packet.campaign;
                    break;
                case "run_ended":
                    if (packet.id == selfId) saveAcknowledged = true;
                    if (Session) { Session.ServerRunEnded = true; Session.Data.campaign.runEnded = true; Session.Notice = "Хардкор завершён: погиб участник команды"; HandlePlayerDeath(); }
                    break;
                case "error":
                    if (Session) Session.Living.Apply(packet);
                    Fail(packet.message);
                    if (Session)
                    {
                        if (string.IsNullOrEmpty(packet.code) || packet.code == "edit") Session.RejectEdit(packet.message);
                        else { Session.Notice = packet.message; if (packet.code == "animal_hit") Session.Animals.Reject(packet.requestId); }
                    }
                    break;
            }
        }

        void BeginNetworkWorld(NetPacket packet)
        {
            InLobby = false;
            StartWorld(packet.seed, true, packet.save, packet.clock > 0 ? packet.clock : 420);
            revision = packet.rev;
            Session.Animals.Apply(packet);
            if (packet.campaign != null) Session.Data.campaign = packet.campaign;
            if (packet.runEnded) { Session.ServerRunEnded = true; Session.Data.campaign.runEnded = true; HandlePlayerDeath(); }
            if (packet.edits != null) foreach (var edit in packet.edits) world.Edit(edit.x, edit.y, edit.z, (ushort)edit.block);
            Session.Living.Apply(packet);
            if (packet.players != null) foreach (var peer in packet.players) SetAvatar(peer);
            status = "Мир подключён • " + code;
            BeginHostMigration();
        }

        void SetAvatar(NetPlayer peer)
        {
            if (peer.id == selfId || !world) return;
            if (!avatars.TryGetValue(peer.id, out var avatar))
            {
                avatar = new GameObject("Peer " + peer.name);
                avatar.AddComponent<CharacterVisual>().Build();
                var body = avatar.AddComponent<CapsuleCollider>();
                body.height = PlayerCapsule.Height; body.radius = PlayerCapsule.Radius;
                body.center = Vector3.up * (PlayerCapsule.Height * .5f);
                avatars.Add(peer.id, avatar);
                avatar.transform.position = new Vector3(peer.x, peer.y - PlayerCapsule.EyeHeight, peer.z);
            }
            avatar.GetComponent<CharacterVisual>().SetEquipment(peer.equipment);
            avatar.GetComponent<CharacterVisual>().SetOffhand(peer.offhand);
            var weaponView = avatar.GetComponent<RemoteWeaponVisual>();
            if (!weaponView) weaponView = avatar.AddComponent<RemoteWeaponVisual>();
            weaponView.Show(peer.weapon);
            targets[peer.id] = new Vector3(peer.x, peer.y - PlayerCapsule.EyeHeight, peer.z);
            avatar.transform.rotation = Quaternion.Euler(0, peer.yaw, 0);
        }

        void Update()
        {
            if (GameAudio.Instance) GameAudio.Instance.TickSoundscape(this);
            if (world && world.Ready && status == "Генерируется мир…") status = "Мир готов";

            foreach (var pair in avatars)
                if (pair.Value && targets.TryGetValue(pair.Key, out var target))
                    pair.Value.transform.position = Vector3.Lerp(pair.Value.transform.position, target, Time.deltaTime * 12);

            if (online && client && client.Connected && !paused && player && world && world.Ready && Time.unscaledTime - lastPosition >= .2f)
            {
                var pos = player.transform.position + Vector3.up * PlayerCapsule.EyeHeight;
                int activeItem = Session.Inventory.Active.count > 0 ? Session.Inventory.Active.item : 0;
                int weapon = Weapons.Has(activeItem) || Items.IsPick(activeItem) || activeItem == 102 || activeItem == 103 ? activeItem : 0;
                var equipment = new int[8];
                int equipmentHash = weapon * 31 + 17 + (Session.Inventory.offhand.count > 0 ? 148 : 0);
                for (int i = 0; i < 8; i++) { var slot = Session.Inventory.equipment[i]; equipment[i] = slot.count > 0 ? slot.item : 0; equipmentHash = unchecked(equipmentHash * 31 + equipment[i]); }
                if (!sentPosition || Time.unscaledTime - lastHeartbeat >= .5f || equipmentHash != previousEquipment || (pos - previousPosition).sqrMagnitude > .0009f || Mathf.Abs(Mathf.DeltaAngle(previousYaw, player.transform.eulerAngles.y)) > 1f)
                {
                    client.Send(new NetPacket { type = "position", x = pos.x, y = pos.y, z = pos.z, yaw = player.transform.eulerAngles.y, weapon = weapon, equipment = equipment, offhand = Session.Inventory.offhand.count > 0 ? 148 : 0 });
                    lastHeartbeat = Time.unscaledTime; previousEquipment = equipmentHash;
                    previousPosition = pos; previousYaw = player.transform.eulerAngles.y; sentPosition = true;
                }
                lastPosition = Time.unscaledTime;
            }
        }

        static Vector3 FindSpawn(int seed)
        {
            for (int r = 0; r < 8; r++)
                for (int z = -r; z <= r; z++)
                    for (int x = -r; x <= r; x++)
                    {
                        int h = TerrainGenerator.Height(x, z, seed);
                        if (BlockRegistry.IsSolid(TerrainGenerator.SampleContent(x, h, z, seed)) &&
                            TerrainGenerator.SampleContent(x, h + 1, z, seed) == 0 &&
                            TerrainGenerator.SampleContent(x, h + 2, z, seed) == 0)
                            return new Vector3(x + .5f, h + 1.2f, z + .5f);
                    }
            return new Vector3(.5f, TerrainGenerator.Height(0, 0, seed) + 10, .5f);
        }

        void OnApplicationQuit() { if (Session) Session.Checkpoint(); }
        void OnDestroy() { LocalLanServer.StopActive(); if (avatarMaterial) Destroy(avatarMaterial); }
    }
}
