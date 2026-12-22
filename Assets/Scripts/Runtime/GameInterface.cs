using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using LestingCraft.Gameplay;
using LestingCraft.Networking;
using LestingCraft.Presentation;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Cold-steel UI theme. Dark blue-gray surfaces, one restrained steel-blue accent,
    /// thin 1px borders instead of soft gradients. Shared by the main menu, the pause
    /// menu and the in-game HUD so every screen reads as one product.
    /// </summary>
    public static class UiTheme
    {
        public static Color Hex(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }
        public static readonly Color Backdrop = Hex(0x05070b, .72f);
        public static readonly Color Scrim = Hex(0x05070b, .60f);
        public static readonly Color Panel = Hex(0x0f141c, .97f);
        public static readonly Color PanelAlt = Hex(0x161e28, .97f);
        public static readonly Color Line = Hex(0x2b3644, 1f);
        public static readonly Color LineSoft = Hex(0x1f2935, 1f);
        public static readonly Color Text = Hex(0xdbe4ef, 1f);
        public static readonly Color TextDim = Hex(0x8493a4, 1f);
        public static readonly Color Accent = Hex(0x6f9fd8, 1f);
        public static readonly Color AccentHot = Hex(0xa9cdee, 1f);
        public static readonly Color Danger = Hex(0xd4695e, 1f);
        public static readonly Color Good = Hex(0x74b98d, 1f);
        public static readonly Color Warn = Hex(0xd8b56f, 1f);
        public static readonly Color BarBg = Hex(0x090d13, .92f);
    }

    /// <summary>
    /// A slider without the stock Slider prefab: a track image plus a fill rect whose
    /// right anchor is driven directly. Pointer click and drag both set the value.
    /// </summary>
    public sealed class UiBar : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        public Action<float> changed;
        public float minValue, maxValue, value;
        RectTransform track, fillRect;

        public void Build(RectTransform trackRect, RectTransform fill, float min, float max, float initial, Action<float> onChanged)
        {
            track = trackRect; fillRect = fill; minValue = min; maxValue = max; changed = onChanged;
            Set(initial, false);
        }

        public void Set(float v, bool notify = true)
        {
            value = Mathf.Clamp(v, minValue, maxValue);
            float n = maxValue > minValue ? (value - minValue) / (maxValue - minValue) : 0f;
            fillRect.anchorMax = new Vector2(Mathf.Clamp01(n), fillRect.anchorMax.y);
            if (notify && changed != null) changed(value);
        }

        float ValueFrom(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out local)) return value;
            float width = track.rect.width;
            float n = width > 1f ? Mathf.Clamp01((local.x - track.rect.xMin) / width) : 0f;
            return minValue + n * (maxValue - minValue);
        }

        public void OnDrag(PointerEventData e) { Set(ValueFrom(e)); }
        public void OnPointerClick(PointerEventData e) { Set(ValueFrom(e)); }
    }

    /// <summary>
    /// A two-state switch drawn as a rounded track with a sliding knob. Click toggles.
    /// </summary>
    public sealed class UiSwitch : MonoBehaviour, IPointerClickHandler
    {
        public Action<bool> changed;
        public Color onColor = UiTheme.Accent, offColor = UiTheme.Line;
        Image track; RectTransform knob; bool on;

        public void Build(Image trackImage, RectTransform knobRect, bool initial, Action<bool> onChanged)
        {
            track = trackImage; knob = knobRect; changed = onChanged;
            Set(initial, false);
        }

        public void Set(bool v, bool notify = true)
        {
            on = v;
            if (track) track.color = v ? onColor : offColor;
            if (knob) knob.anchoredPosition = new Vector2(v ? 12f : -12f, 0f);
            if (notify && changed != null) changed(v);
        }

        public void OnPointerClick(PointerEventData e) { Set(!on); }
    }

    /// <summary>
    /// The whole interface: a tabbed main menu (singleplayer / multiplayer / settings),
    /// the in-game HUD and the Esc pause menu. Everything is built in code with uGUI so
    /// no prefabs or scene serialization are involved; the single Main scene stays clean.
    /// </summary>
    public sealed class GameInterface
    {
        readonly PrototypeGame game;
        Font titleFont, bodyFont;

        Canvas menuCanvas, hudCanvas, pauseCanvas;
        GameObject menuRoot, hudRoot, pauseRoot;
        GameObject menuContent, menuTabBar, menuFooter;
        GameObject singleScreen, multiScreen, settingsScreen;
        GameObject pausePanel, pauseButtons, pauseSettingsHost;
        Text pauseStatus, pauseTitle;
        Button pauseSettingsBack;
        bool pauseSettingsOpen;
        GameObject hudVitals, hudHotbar;
        Text hudClock, hudNotice, hudHint;
        string currentTab = "single";

        // settings controls
        Text presetValue, viewDistanceValue, fovValue, sensitivityValue, sfxValue, ambientValue, volumetricValue;
        UiBar viewDistanceBar, fovBar, sensitivityBar, sfxBar, ambientBar, volumetricBar;
        UiSwitch postSwitch, aoSwitch;

        // hud controls
        UiBar[] vitalBars;
        Text[] vitalValues;
        RawImage[] hotbarIcons;
        Text[] hotbarCounts;
        Image[] hotbarSlots;
        Text noticeText;
        string lastNotice = "";
        float noticeUntil;
        int lastInventoryRevision = -1;
        int lastSelected = -1;

        // multiplayer state
        int selectedServer = -1;
        readonly List<PublicServer> worlds = new List<PublicServer>();
        int selectedWorld = -1;
        InputField serverAddressInput, quickJoinInput, seedInput;
        Text serverStatus, worldStatus, saveStatus;
        GameObject serverListContent, worldListContent;
        Button joinWorldButton;

        public GameInterface(PrototypeGame owner) { game = owner; }

        // ------------------------------------------------------------------ build

        public void Build()
        {
            titleFont = Resources.Load<Font>("UI/Unbounded") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyFont = Resources.Load<Font>("UI/Manrope") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildMenu();
            BuildPause();
            BuildHud();
        }

        RectTransform Rect(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject("Rect", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            rt.pivot = new Vector2(.5f, .5f);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        Image Flat(Transform parent, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool raycast = false)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = raycast;
            return img;
        }

        Image Flat(Transform parent, Color color, bool raycast = false)
        {
            return Flat(parent, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, raycast);
        }

        Text Label(Transform parent, string text, Font font, int size, Color color, TextAnchor anchor,
                   Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool raycast = false)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = color;
            t.alignment = anchor; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = raycast; t.supportRichText = false;
            return t;
        }

        Text Label(Transform parent, string text, Font font, int size, Color color, TextAnchor anchor, bool raycast = false)
        {
            return Label(parent, text, font, size, color, anchor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, raycast);
        }

        Button Button(Transform parent, string text, Font font, int size, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
                      Action onClick, Color fill, Color border)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var go = rt.gameObject; go.name = "Button_" + text;
            var borderImg = go.AddComponent<Image>(); borderImg.color = border; borderImg.raycastTarget = true;
            var inner = Rect(go.transform, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            var fillImg = inner.gameObject.AddComponent<Image>(); fillImg.color = fill; fillImg.raycastTarget = false;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = fillImg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(.78f, .86f, 1f, 1f);
            cb.pressedColor = new Color(.62f, .68f, .78f, 1f);
            cb.disabledColor = new Color(.45f, .48f, .52f, 1f);
            cb.fadeDuration = .07f;
            btn.colors = cb;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(() => onClick());
            var label = Label(go.transform, text, font, size, UiTheme.Text, TextAnchor.MiddleCenter, true);
            Stretch(label.rectTransform);
            return btn;
        }

        Button Button(Transform parent, string text, Action onClick, Color fill, Color border,
                      Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            return Button(parent, text, bodyFont, 26, aMin, aMax, oMin, oMax, onClick, fill, border);
        }

        InputField Input(Transform parent, string value, string placeholder, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var go = rt.gameObject; go.name = "Input";
            var bg = go.AddComponent<Image>(); bg.color = UiTheme.BarBg; bg.raycastTarget = true;
            var textRect = Rect(go.transform, Vector2.zero, Vector2.one, new Vector2(10, 2), new Vector2(-10, -2));
            var text = textRect.gameObject.AddComponent<Text>();
            text.font = bodyFont; text.fontSize = 24; text.color = UiTheme.Text; text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow; text.raycastTarget = false;
            var phRect = Rect(go.transform, Vector2.zero, Vector2.one, new Vector2(10, 2), new Vector2(-10, -2));
            var ph = phRect.gameObject.AddComponent<Text>();
            ph.font = bodyFont; ph.fontSize = 24; ph.color = UiTheme.TextDim; ph.alignment = TextAnchor.MiddleLeft;
            ph.horizontalOverflow = HorizontalWrapMode.Overflow; ph.raycastTarget = false;
            var input = go.AddComponent<InputField>();
            input.textComponent = text; input.placeholder = ph; input.text = value ?? "";
            input.lineType = InputField.LineType.SingleLine; input.characterLimit = 96; input.readOnly = false;
            return input;
        }

        UiBar Bar(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
                  float min, float max, float value, Action<float> changed, Color fillColor)
        {
            var track = Flat(parent, UiTheme.BarBg, aMin, aMax, oMin, oMax, true);
            var fill = Flat(track.transform, fillColor, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, -5), new Vector2(0, 5));
            var bar = track.gameObject.AddComponent<UiBar>();
            bar.Build(track.rectTransform, fill.rectTransform, min, max, value, changed);
            return bar;
        }

        UiSwitch Switch(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool value, Action<bool> changed)
        {
            var track = Flat(parent, value ? UiTheme.Accent : UiTheme.Line, aMin, aMax, oMin, oMax, true);
            var knob = Flat(track.transform, UiTheme.Text, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-9, -9), new Vector2(9, 9));
            var sw = track.gameObject.AddComponent<UiSwitch>();
            sw.Build(track, knob.rectTransform, value, changed);
            return sw;
        }

        GameObject Screen(GameObject parent, string name, out RectTransform rt)
        {
            rt = Rect(parent.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var go = rt.gameObject; go.name = name;
            Flat(rt, UiTheme.Panel);
            return go;
        }

        // ------------------------------------------------------------------- menu

        void BuildMenu()
        {
            menuCanvas = new GameObject("MainMenu").AddComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            menuCanvas.sortingOrder = 100; menuCanvas.overrideSorting = true;
            var scaler = menuCanvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            menuCanvas.gameObject.AddComponent<GraphicRaycaster>();
            if (!UnityEngine.Object.FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            menuRoot = Rect(menuCanvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            menuRoot.name = "MenuRoot";
            Flat(menuRoot.transform, UiTheme.Backdrop);

            Label(menuRoot.transform, "LESTINGCRAFT", titleFont, 82, UiTheme.Text, TextAnchor.MiddleCenter,
                  new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-560, 258), new Vector2(560, 352));
            Label(menuRoot.transform, "N E W   E R A", bodyFont, 26, UiTheme.Accent, TextAnchor.MiddleCenter,
                  new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-400, 224), new Vector2(400, 254));

            menuTabBar = Rect(menuRoot.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-580, 188), new Vector2(580, 224)).gameObject;
            menuTabBar.name = "Tabs";
            MakeTab("ОДИНОЧНАЯ ИГРА", "single", -580, -200);
            MakeTab("МУЛЬТИПЛЕЕР", "multi", -190, 190);
            MakeTab("НАСТРОЙКИ", "settings", 200, 580);

            menuContent = Rect(menuRoot.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-600, -300), new Vector2(600, 180)).gameObject;
            menuContent.name = "Content";

            RectTransform host;
            singleScreen = Screen(menuContent, "Singleplayer", out host);
            BuildSingleplayer(singleScreen);
            multiScreen = Screen(menuContent, "Multiplayer", out host);
            BuildMultiplayer(multiScreen);
            settingsScreen = Screen(menuContent, "Settings", out host);
            BuildSettings(settingsScreen);
            multiScreen.SetActive(false);
            settingsScreen.SetActive(false);
            RefreshTabs();

            menuFooter = Rect(menuRoot.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-600, -432), new Vector2(600, -398)).gameObject;
            Label(menuFooter.transform, "v1.0 • одно естественное мирное пространство", bodyFont, 20, UiTheme.TextDim, TextAnchor.MiddleCenter,
                  new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(860, 0));
            Label(menuFooter.transform, "ESC — меню паузы", bodyFont, 20, UiTheme.TextDim, TextAnchor.MiddleRight,
                  new Vector2(1, 0), new Vector2(1, 0), new Vector2(-320, 0), new Vector2(0, 0));
        }

        void MakeTab(string text, string key, int x0, int x1)
        {
            var btn = Button(menuTabBar.transform, text, bodyFont, 24, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                             new Vector2(x0, -18), new Vector2(x1, 18), () => SelectTab(key), UiTheme.PanelAlt, UiTheme.Line);
            btn.name = "Tab_" + key;
        }

        public void SelectTab(string key)
        {
            currentTab = key;
            singleScreen.SetActive(key == "single");
            multiScreen.SetActive(key == "multi");
            settingsScreen.SetActive(key == "settings");
            RefreshTabs();
            if (key == "multi") RefreshServers();
            if (key == "settings") RefreshSettings();
        }

        /// <summary>
        /// The active tab is filled with the steel accent and reads with dark text;
        /// inactive tabs stay flat blue-gray. Without this the tab bar has no state.
        /// </summary>
        void RefreshTabs()
        {
            foreach (var key in new[] { "single", "multi", "settings" })
            {
                var tab = menuTabBar.transform.Find("Tab_" + key);
                if (!tab) continue;
                var btn = tab.GetComponent<Button>();
                var fill = btn != null ? btn.targetGraphic as Image : null;
                var label = tab.GetComponentInChildren<Text>();
                bool active = currentTab == key;
                if (fill) fill.color = active ? UiTheme.Accent : UiTheme.PanelAlt;
                if (label) label.color = active ? UiTheme.Panel : UiTheme.Text;
            }
        }

        // ------------------------------------------------------------ singleplayer

        void BuildSingleplayer(GameObject host)
        {
            Label(host.transform, "ОДИНОЧНАЯ ИГРА", titleFont, 40, UiTheme.Text, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -66), new Vector2(760, -24));

            var saveCard = Flat(host.transform, UiTheme.PanelAlt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -250), new Vector2(1176, -84));
            saveCard.name = "SaveCard";
            Label(host.transform, "ПОСЛЕДНЕЕ СОХРАНЕНИЕ", bodyFont, 20, UiTheme.Accent, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -122), new Vector2(900, -96));
            saveStatus = Label(host.transform, "", bodyFont, 24, UiTheme.Text, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -162), new Vector2(1120, -128));
            var cont = Button(host.transform, "ПРОДОЛЖИТЬ", bodyFont, 26, new Vector2(0, 1), new Vector2(0, 1),
                              new Vector2(880, -176), new Vector2(1156, -124), () => game.ContinueOffline(), UiTheme.Accent, UiTheme.AccentHot);
            cont.name = "Continue";
            var del = Button(host.transform, "УДАЛИТЬ", bodyFont, 24, new Vector2(0, 1), new Vector2(0, 1),
                             new Vector2(880, -230), new Vector2(1156, -186), () => { LocalSave.Clear(); RefreshSaveCard(); }, UiTheme.Panel, UiTheme.Danger);
            del.name = "DeleteSave";

            var newCard = Flat(host.transform, UiTheme.PanelAlt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -470), new Vector2(1176, -300));
            Label(host.transform, "НОВЫЙ МИР", bodyFont, 20, UiTheme.Accent, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -338), new Vector2(900, -312));
            Label(host.transform, "СИД", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -388), new Vector2(120, -352));
            seedInput = Input(host.transform, "", "случайный", new Vector2(0, 1), new Vector2(0, 1), new Vector2(140, -390), new Vector2(460, -350));
            var modeLabel = Label(host.transform, "РЕЖИМ", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(500, -388), new Vector2(620, -352));
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var b = Button(host.transform, GameRules.ModeNames[i], bodyFont, 22, new Vector2(0, 1), new Vector2(0, 1),
                               new Vector2(640 + i * 176, -390), new Vector2(796 + i * 176, -350),
                               () => { game.SelectedMode = index; RefreshModeButtons(host); }, UiTheme.Panel, UiTheme.Line);
                b.name = "Mode_" + i;
            }
            var create = Button(host.transform, "СОЗДАТЬ МИР", bodyFont, 28, new Vector2(0, 1), new Vector2(0, 1),
                                new Vector2(880, -452), new Vector2(1156, -398), () => CreateWorld(), UiTheme.Accent, UiTheme.AccentHot);
            create.name = "CreateWorld";
            RefreshSaveCard();
            RefreshModeButtons(host);
        }

        void RefreshSaveCard()
        {
            var save = LocalSave.Load();
            if (save == null)
            {
                saveStatus.text = "Сохранений нет — создай новый мир.";
            }
            else
            {
                double hours = (save.clock / 60.0) % 24.0;
                int hh = Mathf.FloorToInt((float)hours);
                int mm = Mathf.FloorToInt((float)((hours - hh) * 60.0));
                saveStatus.text = "Сид " + save.seed + " • " + GameRules.ModeNames[Mathf.Clamp(save.mode, 0, 2)]
                                 + " • время " + hh + ":" + mm.ToString("00");
            }
            var cont = singleScreen.transform.Find("Continue");
            if (cont) cont.gameObject.SetActive(save != null);
        }

        void RefreshModeButtons(GameObject host)
        {
            for (int i = 0; i < 3; i++)
            {
                var t = host.transform.Find("Mode_" + i);
                if (!t) continue;
                var img = t.GetComponent<Button>().targetGraphic as Image;
                if (img) img.color = (game.SelectedMode == i) ? UiTheme.Accent : UiTheme.Panel;
            }
        }

        void CreateWorld()
        {
            int seed;
            if (!int.TryParse(seedInput.text.Trim(), out seed)) seed = Guid.NewGuid().GetHashCode();
            game.PlayNewWorld(seed);
        }

        // ------------------------------------------------------------ multiplayer

        void BuildMultiplayer(GameObject host)
        {
            Label(host.transform, "МУЛЬТИПЛЕЕР", titleFont, 40, UiTheme.Text, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -66), new Vector2(760, -24));
            Label(host.transform, "Серверы", bodyFont, 22, UiTheme.Accent, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -92), new Vector2(560, -66));

            var listPanel = Flat(host.transform, UiTheme.PanelAlt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -300), new Vector2(560, -96));
            var viewport = Rect(listPanel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            viewport.AddComponent<RectMask2D>();
            var scroll = listPanel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 14;
            serverListContent = Rect(viewport.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            scroll.content = serverListContent.GetComponent<RectTransform>();
            var vlg = serverListContent.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6; vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(6, 6, 6, 6);
            serverListContent.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Label(host.transform, "АДРЕС СЕРВЕРА", bodyFont, 20, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -330), new Vector2(560, -306));
            serverAddressInput = Input(host.transform, "", "example.com:443", new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -372), new Vector2(420, -332));
            Button(host.transform, "ДОБАВИТЬ", bodyFont, 22, new Vector2(0, 1), new Vector2(0, 1), new Vector2(430, -372), new Vector2(560, -332),
                   () => AddServer(), UiTheme.Panel, UiTheme.Line);
            Button(host.transform, "УДАЛИТЬ", bodyFont, 22, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -406), new Vector2(160, -372),
                   () => RemoveServer(), UiTheme.Panel, UiTheme.Danger);
            Button(host.transform, "ОБНОВИТЬ", bodyFont, 22, new Vector2(0, 1), new Vector2(0, 1), new Vector2(170, -406), new Vector2(330, -372),
                   () => BrowseSelected(), UiTheme.Panel, UiTheme.Line);
            serverStatus = Label(host.transform, "", bodyFont, 20, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -448), new Vector2(560, -420));

            Label(host.transform, "Миры на сервере", bodyFont, 22, UiTheme.Accent, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(600, -92), new Vector2(1160, -66));
            var worldPanel = Flat(host.transform, UiTheme.PanelAlt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(600, -300), new Vector2(1160, -96));
            var wv = Rect(worldPanel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            wv.AddComponent<RectMask2D>();
            var wscroll = worldPanel.gameObject.AddComponent<ScrollRect>();
            wscroll.viewport = wv.GetComponent<RectTransform>();
            wscroll.horizontal = false; wscroll.vertical = true; wscroll.movementType = ScrollRect.MovementType.Clamped;
            worldListContent = Rect(wv.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            wscroll.content = worldListContent.GetComponent<RectTransform>();
            var wvlg = worldListContent.AddComponent<VerticalLayoutGroup>();
            wvlg.spacing = 6; wvlg.childAlignment = TextAnchor.UpperLeft;
            wvlg.childControlWidth = true; wvlg.childControlHeight = true;
            wvlg.childForceExpandWidth = true; wvlg.childForceExpandHeight = false;
            wvlg.padding = new RectOffset(6, 6, 6, 6);
            worldListContent.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            joinWorldButton = Button(host.transform, "ПОДКЛЮЧИТЬСЯ", bodyFont, 24, new Vector2(0, 1), new Vector2(0, 1),
                              new Vector2(600, -372), new Vector2(900, -330), () => JoinSelectedWorld(), UiTheme.Accent, UiTheme.AccentHot);
            worldStatus = Label(host.transform, "", bodyFont, 20, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(910, -366), new Vector2(1160, -336));

            Label(host.transform, "БЫСТРЫЙ ВХОД ПО КОДУ ИЛИ АДРЕСУ", bodyFont, 20, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(600, -406), new Vector2(1160, -382));
            quickJoinInput = Input(host.transform, "", "код комнаты или адрес", new Vector2(0, 1), new Vector2(0, 1), new Vector2(600, -448), new Vector2(980, -408));
            Button(host.transform, "ВОЙТИ", bodyFont, 22, new Vector2(0, 1), new Vector2(0, 1), new Vector2(990, -448), new Vector2(1160, -408),
                   () => QuickJoin(), UiTheme.Panel, UiTheme.Line);
        }

        void RefreshServers()
        {
            if (serverListContent == null) return;
            for (int i = serverListContent.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(serverListContent.transform.GetChild(i).gameObject);
            var book = game.Servers;
            for (int i = 0; i < book.Count; i++)
            {
                int index = i;
                var entry = book.Servers[i];
                var fill = (i == selectedServer) ? UiTheme.Accent : UiTheme.Panel;
                var b = Button(serverListContent.transform, entry.Title + "\n" + entry.Address, bodyFont, 20,
                               Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, 54),
                               () => { selectedServer = index; RefreshServers(); BrowseSelected(); }, fill, UiTheme.Line);
                var label = b.GetComponentInChildren<Text>();
                if (label) { label.alignment = TextAnchor.MiddleLeft; label.lineSpacing = .92f; }
                var le = b.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 54; le.minWidth = 520;
            }
            if (book.Count == 0)
            {
                var t = Label(serverListContent.transform, "Серверов пока нет.\nДобавь адрес слева.", bodyFont, 22, UiTheme.TextDim, TextAnchor.UpperLeft);
                t.gameObject.AddComponent<LayoutElement>().minHeight = 54;
                t.alignment = TextAnchor.MiddleLeft;
            }
            serverStatus.text = book.Count == 0 ? "Добавь адрес сервера, чтобы начать." : "Выбери сервер и нажми «Обновить».";
        }

        void AddServer()
        {
            string host; int port; string error;
            if (!ServerAddressRules.TryParse(serverAddressInput.text, "", out host, out port, out error))
            {
                serverStatus.text = error; return;
            }
            var entry = new ServerAddress { name = ServerAddressRules.SuggestName(host), host = host, port = port };
            game.Servers.Add(entry);
            game.SaveServers();
            serverAddressInput.text = "";
            selectedServer = game.Servers.Count - 1;
            RefreshServers();
            BrowseSelected();
        }

        void RemoveServer()
        {
            if (selectedServer < 0 || selectedServer >= game.Servers.Count) return;
            game.Servers.RemoveAt(selectedServer);
            game.SaveServers();
            selectedServer = -1;
            RefreshServers();
        }

        void BrowseSelected()
        {
            worlds.Clear(); selectedWorld = -1;
            for (int i = worldListContent.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(worldListContent.transform.GetChild(i).gameObject);
            if (selectedServer < 0 || selectedServer >= game.Servers.Count)
            {
                worldStatus.text = "Выбери сервер в списке слева."; return;
            }
            serverStatus.text = "Запрашиваю список миров…";
            var entry = game.Servers.Servers[selectedServer];
            game.BrowseServers(entry,
                list => { RefreshWorlds(list); },
                error => { serverStatus.text = error; worldStatus.text = "Не удалось получить список."; });
        }

        void RefreshWorlds(PublicServer[] list)
        {
            for (int i = worldListContent.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(worldListContent.transform.GetChild(i).gameObject);
            worlds.Clear();
            if (list != null) worlds.AddRange(list);
            for (int i = 0; i < worlds.Count; i++)
            {
                int index = i;
                var w = worlds[i];
                string text = w.name + "\n" + w.PopulationText + (w.offline ? " • не в сети" : " • в сети");
                var fill = (i == selectedWorld) ? UiTheme.Accent : UiTheme.Panel;
                var b = Button(worldListContent.transform, text, bodyFont, 20, Vector2.zero, Vector2.one,
                               new Vector2(0, 0), new Vector2(0, 54), () => { selectedWorld = index; RefreshWorlds(worlds.ToArray()); },
                               fill, UiTheme.Line);
                var label = b.GetComponentInChildren<Text>();
                if (label) { label.alignment = TextAnchor.MiddleLeft; label.lineSpacing = .92f; }
                b.gameObject.AddComponent<LayoutElement>().minHeight = 54;
            }
            if (selectedServer >= 0 && selectedServer < game.Servers.Count)
                serverStatus.text = "Сервер: " + game.Servers.Servers[selectedServer].Address;
            worldStatus.text = worlds.Count == 0 ? "На сервере нет опубликованных миров." : "Выбери мир и нажми «Подключиться».";
        }

        void JoinSelectedWorld()
        {
            if (selectedWorld < 0 || selectedWorld >= worlds.Count) { worldStatus.text = "Сначала выбери мир."; return; }
            var w = worlds[selectedWorld];
            game.JoinPublishedWorld(game.Servers.Servers[selectedServer].Url, w.code, w.name);
        }

        void QuickJoin()
        {
            string raw = quickJoinInput.text.Trim();
            if (raw.Length == 0) { worldStatus.text = "Введи код комнаты или адрес."; return; }
            game.QuickJoinByCodeOrAddress(raw, error => { worldStatus.text = error; });
        }

        // --------------------------------------------------------------- settings

        void BuildSettings(GameObject host)
        {
            Label(host.transform, "НАСТРОЙКИ", titleFont, 40, UiTheme.Text, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -66), new Vector2(760, -24));

            // Row geometry: row i spans y = Top(i)-30 .. Top(i); every control is centred in it.
            float Top(int i) { return -76 - i * 42; }

            settingsRow(host, 0, "Пресет графики", Top);
            presetValue = Label(host.transform, "", bodyFont, 24, UiTheme.TextDim, TextAnchor.MiddleRight,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(900, Top(0) - 25), new Vector2(1150, Top(0) - 5));
            Button(host.transform, "СМЕНИТЬ", bodyFont, 22, new Vector2(0, 1), new Vector2(0, 1), new Vector2(760, Top(0) - 29), new Vector2(890, Top(0) - 1),
                   () => CyclePreset(), UiTheme.Panel, UiTheme.Line);

            settingsRow(host, 1, "Дальность прорисовки", Top);
            viewDistanceBar = Bar(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(760, Top(1) - 25), new Vector2(1040, Top(1) - 5),
                                  VisualQualityPolicy.MinViewDistance, VisualQualityPolicy.MaxViewDistance(VisualSettings.IsMobile),
                                  VisualSettings.Current != null ? VisualSettings.Current.ViewDistance : 3, v => {
                                      int rounded = Mathf.RoundToInt(v);
                                      if (VisualSettings.Current != null) { VisualSettings.Current.ViewDistance = rounded; VisualSettings.Current.Save(); }
                                      if (viewDistanceValue) viewDistanceValue.text = rounded + " чанков";
                                  }, UiTheme.Accent);
            viewDistanceValue = Label(host.transform, "", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(1050, Top(1) - 27), new Vector2(1150, Top(1) + 1));

            settingsRow(host, 2, "Объёмный туман", Top);
            volumetricBar = Bar(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(760, Top(2) - 25), new Vector2(1040, Top(2) - 5), 0, 2,
                                VisualSettings.Current != null ? VisualSettings.Current.VolumetricQuality : 1, v => {
                                    int rounded = Mathf.RoundToInt(v);
                                    if (VisualSettings.Current != null) { VisualSettings.Current.VolumetricQuality = rounded; VisualSettings.Current.Save(); }
                                    if (volumetricValue) volumetricValue.text = rounded == 0 ? "низкое" : rounded == 1 ? "среднее" : "высокое";
                                }, UiTheme.Accent);
            volumetricValue = Label(host.transform, "", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(1050, Top(2) - 27), new Vector2(1150, Top(2) + 1));

            settingsRow(host, 3, "Поле зрения", Top);
            fovBar = Bar(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(760, Top(3) - 25), new Vector2(1040, Top(3) - 5), 60, 100,
                         VisualSettings.Current != null ? VisualSettings.Current.FieldOfView : 75, v => {
                             if (VisualSettings.Current != null) { VisualSettings.Current.FieldOfView = Mathf.RoundToInt(v); VisualSettings.Current.Save(); }
                             if (fovValue) fovValue.text = Mathf.RoundToInt(v) + "°";
                         }, UiTheme.Accent);
            fovValue = Label(host.transform, "", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(1050, Top(3) - 27), new Vector2(1150, Top(3) + 1));

            settingsRow(host, 4, "Чувствительность мыши", Top);
            sensitivityBar = Bar(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(760, Top(4) - 25), new Vector2(1040, Top(4) - 5), .04f, .25f,
                                 VisualSettings.Current != null ? VisualSettings.Current.Sensitivity : .10f, v => {
                                     if (VisualSettings.Current != null) { VisualSettings.Current.Sensitivity = v; VisualSettings.Current.Save(); }
                                     if (sensitivityValue) sensitivityValue.text = v.ToString("0.00");
                                 }, UiTheme.Accent);
            sensitivityValue = Label(host.transform, "", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(1050, Top(4) - 27), new Vector2(1150, Top(4) + 1));

            settingsRow(host, 5, "Постобработка", Top);
            postSwitch = Switch(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(1090, Top(5) - 28), new Vector2(1150, Top(5) - 4),
                                VisualSettings.Current != null && VisualSettings.Current.PostEffects, v => {
                                    if (VisualSettings.Current != null) { VisualSettings.Current.PostEffects = v; VisualSettings.Current.Save(); }
                                });

            settingsRow(host, 6, "Объёмное освещение (SSAO)", Top);
            aoSwitch = Switch(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(1090, Top(6) - 28), new Vector2(1150, Top(6) - 4),
                              VisualSettings.Current != null && VisualSettings.Current.AmbientOcclusion, v => {
                                  if (VisualSettings.Current != null) { VisualSettings.Current.AmbientOcclusion = v; VisualSettings.Current.Save(); }
                              });

            settingsRow(host, 7, "Громкость эффектов", Top);
            sfxBar = Bar(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(760, Top(7) - 25), new Vector2(1040, Top(7) - 5), 0, 1,
                         VisualSettings.Current != null ? VisualSettings.Current.SfxVolume : .8f, v => {
                             if (VisualSettings.Current != null) { VisualSettings.Current.SfxVolume = v; VisualSettings.Current.Save(); }
                             if (sfxValue) sfxValue.text = Mathf.RoundToInt(v * 100) + "%";
                         }, UiTheme.Accent);
            sfxValue = Label(host.transform, "", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(1050, Top(7) - 27), new Vector2(1150, Top(7) + 1));

            settingsRow(host, 8, "Громкость звука среды", Top);
            ambientBar = Bar(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(760, Top(8) - 25), new Vector2(1040, Top(8) - 5), 0, 1,
                             VisualSettings.Current != null ? VisualSettings.Current.AmbientVolume : .65f, v => {
                                 if (VisualSettings.Current != null) { VisualSettings.Current.AmbientVolume = v; VisualSettings.Current.Save(); }
                                 if (ambientValue) ambientValue.text = Mathf.RoundToInt(v * 100) + "%";
                             }, UiTheme.Accent);
            ambientValue = Label(host.transform, "", bodyFont, 22, UiTheme.TextDim, TextAnchor.MiddleLeft,
                  new Vector2(0, 1), new Vector2(0, 1), new Vector2(1050, Top(8) - 27), new Vector2(1150, Top(8) + 1));

            Button(host.transform, "СБРОСИТЬ", bodyFont, 22, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -474), new Vector2(220, -438),
                   () => ResetSettings(), UiTheme.Panel, UiTheme.Danger);
        }

        void settingsRow(GameObject host, int index, string title, Func<int, float> top)
        {
            float edge = top(index);
            var row = Rect(host.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, edge - 30), new Vector2(1150, edge));
            Flat(row, index % 2 == 0 ? UiTheme.PanelAlt : UiTheme.Panel);
            var titleLabel = Label(row.transform, title, bodyFont, 24, UiTheme.Text, TextAnchor.MiddleLeft, true);
            titleLabel.rectTransform.anchorMin = new Vector2(0, 0); titleLabel.rectTransform.anchorMax = new Vector2(0, 1);
            titleLabel.rectTransform.offsetMin = new Vector2(16, 0); titleLabel.rectTransform.offsetMax = new Vector2(700, 0);
        }

        void CyclePreset()
        {
            if (VisualSettings.Current == null) return;
            int max = VisualSettings.IsMobile ? VisualQualityPolicy.Ultra : VisualQualityPolicy.Extreme;
            int next = VisualSettings.Current.Preset + 1;
            if (next > max) next = VisualQualityPolicy.Mobile;
            VisualSettings.Current.ApplyPreset(next);
            RefreshSettings();
        }

        void ResetSettings()
        {
            if (VisualSettings.Current == null) return;
            VisualSettings.Current.ApplyPreset(VisualQualityPolicy.DefaultPreset(VisualSettings.IsMobile));
            VisualSettings.Current.Sensitivity = .10f;
            VisualSettings.Current.FieldOfView = 75f;
            VisualSettings.Current.SfxVolume = .80f;
            VisualSettings.Current.AmbientVolume = .65f;
            VisualSettings.Current.Save();
            RefreshSettings();
        }

        public void RefreshSettings()
        {
            if (VisualSettings.Current == null) return;
            string[] names = { "Мобильный", "Баланс", "Высокий", "Ультра", "Кинематографичный", "Frontier", "Экстремум" };
            int p = VisualSettings.Current.Preset;
            if (presetValue) presetValue.text = p >= 0 && p < names.Length ? names[p] : p.ToString();
            if (viewDistanceBar) viewDistanceBar.Set(VisualSettings.Current.ViewDistance, false);
            if (viewDistanceValue) viewDistanceValue.text = VisualSettings.Current.ViewDistance + " чанков";
            if (volumetricBar) volumetricBar.Set(VisualSettings.Current.VolumetricQuality, false);
            if (volumetricValue) volumetricValue.text = VisualSettings.Current.VolumetricQuality == 0 ? "низкое" : VisualSettings.Current.VolumetricQuality == 1 ? "среднее" : "высокое";
            if (fovBar) fovBar.Set(VisualSettings.Current.FieldOfView, false);
            if (fovValue) fovValue.text = Mathf.RoundToInt(VisualSettings.Current.FieldOfView) + "°";
            if (sensitivityBar) sensitivityBar.Set(VisualSettings.Current.Sensitivity, false);
            if (sensitivityValue) sensitivityValue.text = VisualSettings.Current.Sensitivity.ToString("0.00");
            if (sfxBar) sfxBar.Set(VisualSettings.Current.SfxVolume, false);
            if (sfxValue) sfxValue.text = Mathf.RoundToInt(VisualSettings.Current.SfxVolume * 100) + "%";
            if (ambientBar) ambientBar.Set(VisualSettings.Current.AmbientVolume, false);
            if (ambientValue) ambientValue.text = Mathf.RoundToInt(VisualSettings.Current.AmbientVolume * 100) + "%";
            if (postSwitch) postSwitch.Set(VisualSettings.Current.PostEffects, false);
            if (aoSwitch) aoSwitch.Set(VisualSettings.Current.AmbientOcclusion, false);
        }

        // ------------------------------------------------------------------ pause

        void BuildPause()
        {
            pauseCanvas = new GameObject("PauseMenu").AddComponent<Canvas>();
            pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pauseCanvas.sortingOrder = 300; pauseCanvas.overrideSorting = true;
            pauseCanvas.gameObject.AddComponent<GraphicRaycaster>();
            pauseCanvas.gameObject.SetActive(false);

            pauseRoot = Rect(pauseCanvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            pauseRoot.name = "PauseRoot";
            Flat(pauseRoot.transform, UiTheme.Scrim);

            pausePanel = Rect(pauseRoot.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-310, -290), new Vector2(310, 290)).gameObject;
            pausePanel.name = "PausePanel";
            var border = Flat(pausePanel.transform, UiTheme.Line);
            var inner = Rect(pausePanel.transform, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1)).gameObject;
            Flat(inner.transform, UiTheme.Panel);

            pauseTitle = Label(inner.transform, "ПАУЗА", titleFont, 48, UiTheme.Text, TextAnchor.MiddleCenter);
            pauseTitle.rectTransform.anchorMin = new Vector2(0, 1); pauseTitle.rectTransform.anchorMax = new Vector2(1, 1);
            pauseTitle.rectTransform.offsetMin = new Vector2(0, -86); pauseTitle.rectTransform.offsetMax = new Vector2(0, -28);

            pauseButtons = new GameObject("PauseButtons", typeof(RectTransform));
            pauseButtons.transform.SetParent(inner.transform, false);
            Stretch(pauseButtons.GetComponent<RectTransform>());

            Button(pauseButtons.transform, "ПРОДОЛЖИТЬ", bodyFont, 28, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -130), new Vector2(580, -176),
                   () => SetPaused(false), UiTheme.Accent, UiTheme.AccentHot);
            Button(pauseButtons.transform, "СОХРАНИТЬ", bodyFont, 26, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -196), new Vector2(580, -240),
                   () => SaveFromPause(), UiTheme.PanelAlt, UiTheme.Line);
            Button(pauseButtons.transform, "НАСТРОЙКИ", bodyFont, 26, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -258), new Vector2(580, -302),
                   () => OpenPauseSettings(), UiTheme.PanelAlt, UiTheme.Line);
            Button(pauseButtons.transform, "ВЫЙТИ В ГЛАВНОЕ МЕНЮ", bodyFont, 26, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -320), new Vector2(580, -364),
                   () => ExitToMenu(), UiTheme.PanelAlt, UiTheme.Danger);

            pauseStatus = Label(inner.transform, "", bodyFont, 20, UiTheme.TextDim, TextAnchor.MiddleCenter);
            pauseStatus.rectTransform.anchorMin = new Vector2(0, 0); pauseStatus.rectTransform.anchorMax = new Vector2(1, 0);
            pauseStatus.rectTransform.offsetMin = new Vector2(20, 22); pauseStatus.rectTransform.offsetMax = new Vector2(-20, 74);

            pauseSettingsHost = new GameObject("PauseSettingsHost", typeof(RectTransform));
            pauseSettingsHost.transform.SetParent(inner.transform, false);
            Stretch(pauseSettingsHost.GetComponent<RectTransform>());
            pauseSettingsHost.SetActive(false);

            pauseSettingsBack = Button(inner.transform, "НАЗАД", bodyFont, 24, new Vector2(1, 1), new Vector2(1, 1),
                                       new Vector2(-240, -66), new Vector2(-20, -20), () => ClosePauseSettings(), UiTheme.PanelAlt, UiTheme.Line);
            pauseSettingsBack.gameObject.SetActive(false);
        }

        void SaveFromPause()
        {
            if (game.Session != null) game.Session.Checkpoint();
            pauseStatus.text = "Прогресс сохранён.";
        }

        void OpenPauseSettings()
        {
            pauseSettingsOpen = true;
            pauseButtons.SetActive(false);
            pauseStatus.gameObject.SetActive(false);
            pauseTitle.gameObject.SetActive(false);
            pauseSettingsBack.gameObject.SetActive(true);
            pauseSettingsHost.SetActive(true);
            if (settingsScreen.transform.parent != pauseSettingsHost)
            {
                settingsScreen.transform.SetParent(pauseSettingsHost.transform, false);
                Stretch(settingsScreen.GetComponent<RectTransform>());
            }
            settingsScreen.SetActive(true);
            RefreshSettings();
        }

        public void ClosePauseSettings()
        {
            pauseSettingsOpen = false;
            if (settingsScreen.transform.parent != menuContent)
            {
                settingsScreen.transform.SetParent(menuContent.transform, false);
                Stretch(settingsScreen.GetComponent<RectTransform>());
            }
            settingsScreen.SetActive(currentTab == "settings");
            pauseSettingsHost.SetActive(false);
            pauseSettingsBack.gameObject.SetActive(false);
            pauseTitle.gameObject.SetActive(true);
            pauseStatus.gameObject.SetActive(true);
            if (pauseButtons) pauseButtons.SetActive(true);
        }

        void ExitToMenu()
        {
            SetPaused(false);
            game.ReturnToMenu();
        }

        // -------------------------------------------------------------------- hud

        void BuildHud()
        {
            hudCanvas = new GameObject("Hud").AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 200; hudCanvas.overrideSorting = true;
            hudCanvas.gameObject.SetActive(false);

            hudRoot = Rect(hudCanvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            hudRoot.name = "HudRoot";

            // crosshair
            Flat(hudRoot.transform, new Color(1, 1, 1, .8f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-9, -1), new Vector2(9, 1));
            Flat(hudRoot.transform, new Color(1, 1, 1, .8f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-1, -9), new Vector2(1, 9));

            // vitals
            hudVitals = Rect(hudRoot.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 20), new Vector2(340, 210)).gameObject;
            hudVitals.name = "Vitals";
            Flat(hudVitals.transform, new Color(0.04f, 0.06f, 0.09f, .55f));
            string[] names = { "ЗДОРОВЬЕ", "ГОЛОД", "ЖАЖДА", "СТАМИНА", "ДЫХАНИЕ", "ТЕМПЕРАТУРА" };
            Color[] colors = { UiTheme.Danger, UiTheme.Warn, UiTheme.Accent, UiTheme.Good, UiTheme.AccentHot, UiTheme.Warn };
            vitalBars = new UiBar[6];
            vitalValues = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                float y = 168 - i * 26;
                var l = Label(hudVitals.transform, names[i], bodyFont, 16, UiTheme.TextDim, TextAnchor.MiddleLeft);
                l.rectTransform.anchorMin = new Vector2(0, 0); l.rectTransform.anchorMax = new Vector2(0, 0);
                l.rectTransform.offsetMin = new Vector2(14, y); l.rectTransform.offsetMax = new Vector2(110, y + 20);
                vitalBars[i] = Bar(hudVitals.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(116, y + 2), new Vector2(266, y + 16),
                                   0, 100, 100, null, colors[i]);
                vitalValues[i] = Label(hudVitals.transform, "", bodyFont, 16, UiTheme.Text, TextAnchor.MiddleRight);
                vitalValues[i].rectTransform.anchorMin = new Vector2(0, 0); vitalValues[i].rectTransform.anchorMax = new Vector2(0, 0);
                vitalValues[i].rectTransform.offsetMin = new Vector2(268, y); vitalValues[i].rectTransform.offsetMax = new Vector2(320, y + 20);
            }

            // hotbar
            hudHotbar = Rect(hudRoot.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-277, -110), new Vector2(277, -52)).gameObject;
            hudHotbar.name = "Hotbar";
            Flat(hudHotbar.transform, new Color(0.04f, 0.06f, 0.09f, .5f));
            hotbarIcons = new RawImage[Inventory.HotbarCount];
            hotbarCounts = new Text[Inventory.HotbarCount];
            hotbarSlots = new Image[Inventory.HotbarCount];
            for (int i = 0; i < Inventory.HotbarCount; i++)
            {
                float x = -266 + i * 60;
                hotbarSlots[i] = Flat(hudHotbar.transform, UiTheme.PanelAlt, new Vector2(0, 0), new Vector2(0, 0),
                                      new Vector2(x, 6), new Vector2(x + 52, 52));
                var iconRect = Rect(hudHotbar.transform, new Vector2(0, 0), new Vector2(0, 0),
                                    new Vector2(x + 5, 11), new Vector2(x + 47, 47));
                hotbarIcons[i] = iconRect.gameObject.AddComponent<RawImage>();
                hotbarIcons[i].uvRect = new Rect(0, 0, 1, 1);
                hotbarCounts[i] = Label(hudHotbar.transform, "", bodyFont, 18, UiTheme.Text, TextAnchor.LowerRight);
                hotbarCounts[i].rectTransform.anchorMin = new Vector2(0, 0); hotbarCounts[i].rectTransform.anchorMax = new Vector2(0, 0);
                hotbarCounts[i].rectTransform.offsetMin = new Vector2(x + 26, 6); hotbarCounts[i].rectTransform.offsetMax = new Vector2(x + 52, 28);
                var key = Label(hudHotbar.transform, (i + 1).ToString(), bodyFont, 14, UiTheme.TextDim, TextAnchor.UpperLeft);
                key.rectTransform.anchorMin = new Vector2(0, 0); key.rectTransform.anchorMax = new Vector2(0, 0);
                key.rectTransform.offsetMin = new Vector2(x + 5, 30); key.rectTransform.offsetMax = new Vector2(x + 26, 50);
            }

            // clock / weather
            hudClock = Label(hudRoot.transform, "", bodyFont, 22, UiTheme.Text, TextAnchor.UpperRight);
            hudClock.rectTransform.anchorMin = new Vector2(1, 1); hudClock.rectTransform.anchorMax = new Vector2(1, 1);
            hudClock.rectTransform.offsetMin = new Vector2(-380, -44); hudClock.rectTransform.offsetMax = new Vector2(-20, -14);

            // notice
            noticeText = Label(hudRoot.transform, "", bodyFont, 24, UiTheme.Text, TextAnchor.MiddleCenter);
            noticeText.rectTransform.anchorMin = new Vector2(.5f, 1); noticeText.rectTransform.anchorMax = new Vector2(.5f, 1);
            noticeText.rectTransform.offsetMin = new Vector2(-520, -84); noticeText.rectTransform.offsetMax = new Vector2(520, -44);

            hudHint = Label(hudRoot.transform, "ESC — меню", bodyFont, 18, UiTheme.TextDim, TextAnchor.LowerRight);
            hudHint.rectTransform.anchorMin = new Vector2(1, 0); hudHint.rectTransform.anchorMax = new Vector2(1, 0);
            hudHint.rectTransform.offsetMin = new Vector2(-200, -40); hudHint.rectTransform.offsetMax = new Vector2(-20, -14);
        }

        // ----------------------------------------------------------------- update

        public void Update()
        {
            if (hudCanvas && hudCanvas.gameObject.activeSelf && game.Session != null && game.InWorld)
            {
                RefreshVitals();
                RefreshHotbar();
                RefreshClock();
                RefreshNotice();
            }
        }

        void RefreshVitals()
        {
            var v = game.Session.Vitals;
            if (v == null) return;
            float[] values = { v.health, v.hunger, v.thirst, v.stamina, v.air, v.temperature };
            for (int i = 0; i < 6; i++)
            {
                float shown = i == 5 ? Mathf.InverseLerp(30, 41, values[i]) * 100f : values[i];
                if (vitalBars[i]) vitalBars[i].Set(shown, false);
                if (vitalValues[i]) vitalValues[i].text = i == 5 ? values[i].ToString("0.0") : Mathf.RoundToInt(values[i]).ToString();
            }
        }

        void RefreshHotbar()
        {
            var inv = game.Session.Inventory;
            if (inv == null) return;
            bool changed = inv.revision != lastInventoryRevision || inv.selected != lastSelected;
            lastInventoryRevision = inv.revision; lastSelected = inv.selected;
            for (int i = 0; i < Inventory.HotbarCount; i++)
            {
                if (hotbarSlots[i]) hotbarSlots[i].color = (inv.selected == i) ? UiTheme.Accent : UiTheme.PanelAlt;
                var stack = inv.slots[i];
                if (changed)
                {
                    if (stack != null && stack.count > 0 && Items.Exists(stack.item))
                    {
                        var tex = Resources.Load<Texture2D>("Generated/Icons/Item" + stack.item);
                        if (hotbarIcons[i]) { hotbarIcons[i].texture = tex; hotbarIcons[i].color = Color.white; }
                        if (hotbarCounts[i]) hotbarCounts[i].text = stack.count > 1 ? stack.count.ToString() : "";
                    }
                    else
                    {
                        if (hotbarIcons[i]) hotbarIcons[i].texture = null;
                        if (hotbarCounts[i]) hotbarCounts[i].text = "";
                    }
                }
            }
        }

        void RefreshClock()
        {
            var s = game.Session;
            if (s == null || hudClock == null) return;
            double clock = s.Data.clock;
            int day = Mathf.FloorToInt((float)(clock / 1440.0)) + 1;
            double hour = (clock / 60.0) % 24.0;
            int hh = Mathf.FloorToInt((float)hour);
            int mm = Mathf.FloorToInt((float)((hour - hh) * 60.0));
            string weather = "Ясно";
            if (s.Weather != null)
            {
                switch (s.Weather.Sample.Kind)
                {
                    case WeatherKind.Clear: weather = "Ясно"; break;
                    case WeatherKind.Cloudy: weather = "Облачно"; break;
                    case WeatherKind.Rain: weather = "Дождь"; break;
                    case WeatherKind.Snow: weather = "Снег"; break;
                    case WeatherKind.Storm: weather = "Гроза"; break;
                }
            }
            hudClock.text = "День " + day + "  •  " + hh.ToString("00") + ":" + mm.ToString("00") + "  •  " + weather
                          + "  •  " + GameRules.ModeNames[Mathf.Clamp(s.Data.mode, 0, 2)];
        }

        void RefreshNotice()
        {
            if (noticeText == null || game.Session == null) return;
            string text = game.Session.Notice ?? "";
            if (text != lastNotice)
            {
                lastNotice = text;
                noticeUntil = Time.realtimeSinceStartup + 4f;
            }
            float left = noticeUntil - Time.realtimeSinceStartup;
            float a = left > 1f ? 1f : Mathf.Clamp01(left);
            noticeText.text = text;
            noticeText.color = new Color(UiTheme.Text.r, UiTheme.Text.g, UiTheme.Text.b, a);
        }

        // ------------------------------------------------------------- pause state

        public void TogglePause()
        {
            if (!game.InWorld || game.Session == null) return;
            if (game.Session.Vitals != null && game.Session.Vitals.dead) return;
            if (game.Session.Data != null && game.Session.Data.campaign != null && game.Session.Data.campaign.runEnded) return;
            SetPaused(!game.paused);
        }

        public void SetPaused(bool paused)
        {
            if (!paused && pauseSettingsOpen) ClosePauseSettings();
            game.paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (pauseCanvas) pauseCanvas.gameObject.SetActive(paused);
            if (hudCanvas) hudCanvas.gameObject.SetActive(!paused && game.InWorld);
            if (paused) RefreshPauseStatus();
            game.SetCursor(!paused);
        }

        void RefreshPauseStatus()
        {
            if (pauseStatus == null) return;
            string text = "";
            if (game.Online) text = "Сервер: " + game.Endpoint;
            else if (game.IsHostingLan) text = "LAN: " + game.ActiveLanAddress;
            else text = "Одиночный мир";
            pauseStatus.text = text;
        }

        // ------------------------------------------------------------------ shell

        public void ShowMenu(bool show)
        {
            pauseSettingsOpen = false;
            if (pauseButtons) pauseButtons.SetActive(true);
            if (pauseSettingsBack) pauseSettingsBack.gameObject.SetActive(false);
            if (pauseTitle) pauseTitle.gameObject.SetActive(true);
            if (pauseStatus) pauseStatus.gameObject.SetActive(true);
            if (pauseSettingsHost) pauseSettingsHost.SetActive(false);
            if (menuCanvas) menuCanvas.gameObject.SetActive(show);
            if (hudCanvas) hudCanvas.gameObject.SetActive(false);
            if (pauseCanvas) pauseCanvas.gameObject.SetActive(false);
            if (settingsScreen && settingsScreen.transform.parent != menuContent)
            {
                settingsScreen.transform.SetParent(menuContent.transform, false);
                Stretch(settingsScreen.GetComponent<RectTransform>());
            }
            if (show)
            {
                SelectTab(currentTab);
                if (game.MenuCameraRig && Camera.main)
                {
                    Camera.main.transform.SetParent(game.MenuCameraRig, false);
                    Camera.main.transform.localPosition = Vector3.zero;
                    Camera.main.transform.localRotation = Quaternion.identity;
                    Camera.main.clearFlags = CameraClearFlags.Skybox;
                }
            }
        }

        public void OnEnteredWorld()
        {
            if (menuCanvas) menuCanvas.gameObject.SetActive(false);
            if (pauseCanvas) pauseCanvas.gameObject.SetActive(false);
            if (hudCanvas) hudCanvas.gameObject.SetActive(true);
            Time.timeScale = 1f;
            lastInventoryRevision = -1;
        }

        public void OnLeftWorld()
        {
            if (hudCanvas) hudCanvas.gameObject.SetActive(false);
            if (pauseCanvas) pauseCanvas.gameObject.SetActive(false);
            Time.timeScale = 1f;
            game.paused = true;
            game.SetCursor(false);
        }
    }
}
