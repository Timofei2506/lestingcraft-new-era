using UnityEngine;
using UnityEngine.UI;
using LestingCraft.Gameplay;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// In-world HUD: day/weather pill, coordinates, vitals, hotbar and transient
    /// notices. Reads the live session every frame, so it stays honest to gameplay.
    /// </summary>
    public sealed class EmberHud
    {
        const int SlotSize = 56;
        const int Gap = 5;

        readonly PrototypeGame game;

        Canvas canvas;
        GameObject root;
        Text clock, coords, notice, hint, selectedName;
        Image[] hotbarSlots;
        RawImage[] hotbarIcons;
        Text[] hotbarCounts;
        Image healthFill, hungerFill, tempFill, staminaFill;
        int lastRevision = -1, lastSelected = -1;
        float noticeUntil;
        string lastNotice = "";

        public bool Hidden { get; set; }

        public EmberHud(PrototypeGame game) { this.game = game; }

        public void Build()
        {
            canvas = new GameObject("EmberHud").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            canvas.overrideSorting = true;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            root = EmberUI.Rect(canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            root.name = "HudRoot";

            BuildPills();
            BuildVitals();
            BuildHotbar();

            notice = EmberUI.Label(root.transform, "", EmberTheme.BodyFont, 22, EmberTheme.Text, TextAnchor.MiddleCenter,
                                   new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-460, -96), new Vector2(460, -56));
            hint = EmberUI.Label(root.transform, "ESC — пауза · E — инвентарь · 1…9 — слот · F1 — скрыть", EmberTheme.BodyFont, 15,
                                 EmberTheme.TextMute, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(1, 0),
                                 new Vector2(-360, 18), new Vector2(-24, 44));
            selectedName = EmberUI.Label(root.transform, "", EmberTheme.BodyFont, 17, EmberTheme.Text, TextAnchor.LowerCenter,
                                         new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-300, 116), new Vector2(300, 142));

            canvas.gameObject.SetActive(false);
        }

        void BuildPills()
        {
            var clockPill = EmberUI.Round(root.transform, EmberTheme.Hex(0x080607, .58f),
                                          new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -52), new Vector2(392, -18));
            clockPill.raycastTarget = false;
            EmberUI.Icon(clockPill.transform, "clock", EmberTheme.AccentHi, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -8), new Vector2(28, 8));
            clock = EmberUI.Label(clockPill.transform, "", EmberTheme.BodyFont, 16, EmberTheme.Text, TextAnchor.MiddleLeft,
                                  new Vector2(0, 0), new Vector2(1, 1), new Vector2(38, 0), new Vector2(-10, 0));
            clock.fontStyle = FontStyle.Bold;

            var coordPill = EmberUI.Round(root.transform, EmberTheme.Hex(0x080607, .58f),
                                          new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -88), new Vector2(280, -58));
            coordPill.raycastTarget = false;
            coords = EmberUI.Label(coordPill.transform, "", EmberTheme.BodyFont, 15, EmberTheme.TextDim, TextAnchor.MiddleLeft,
                                   new Vector2(0, 0), new Vector2(1, 1), new Vector2(12, 0), new Vector2(-10, 0));
        }

        void BuildVitals()
        {
            float bottom = 108f;
            RectTransform unusedTrack;
            healthFill = StatBar("Сердце", EmberTheme.Hex(0xd8352a), -150f, bottom + 30f, out unusedTrack);
            hungerFill = StatBar("Сытость", EmberTheme.Hex(0xd08a12), -150f, bottom + 10f, out unusedTrack);
            tempFill = StatBar("Тепло", EmberTheme.Hex(0x3a7bd5), 40f, bottom + 10f, out unusedTrack);
            staminaFill = StatBar("Силы", EmberTheme.Hex(0x5ed17a), 40f, bottom + 30f, out unusedTrack);
        }

        Image StatBar(string name, Color color, float x, float y, out RectTransform track)
        {
            var rt = EmberUI.Rect(root.transform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                                  new Vector2(x, y), new Vector2(x + 110, y + 14));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = EmberTheme.Hex(0x000000, .5f);
            bg.raycastTarget = false;
            var fill = EmberUI.Rect(rt, Vector2.zero, new Vector2(1, 1), Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            fill.color = color;
            fill.raycastTarget = false;
            track = rt;
            return fill;
        }

        void BuildHotbar()
        {
            int count = Inventory.HotbarCount;
            float width = count * SlotSize + (count - 1) * Gap;
            var bar = EmberUI.Round(root.transform, EmberTheme.Hex(0x080607, .5f),
                                    new Vector2(.5f, 0), new Vector2(.5f, 0),
                                    new Vector2(-width * .5f - 6, 26), new Vector2(width * .5f + 6, 26 + SlotSize + 12));
            bar.raycastTarget = false;

            hotbarSlots = new Image[count];
            hotbarIcons = new RawImage[count];
            hotbarCounts = new Text[count];
            for (int i = 0; i < count; i++)
            {
                float x = -width * .5f + i * (SlotSize + Gap);
                var slot = EmberUI.Rect(bar.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                                        new Vector2(x, -SlotSize * .5f), new Vector2(x + SlotSize, SlotSize * .5f));
                var slotImage = slot.gameObject.AddComponent<Image>();
                slotImage.sprite = EmberTheme.Rounded;
                slotImage.type = Image.Type.Sliced;
                slotImage.color = EmberTheme.Hex(0xffffff, .07f);
                slotImage.raycastTarget = false;
                hotbarSlots[i] = slotImage;

                var iconRect = EmberUI.Rect(slot, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
                hotbarIcons[i] = iconRect.gameObject.AddComponent<RawImage>();
                hotbarIcons[i].raycastTarget = false;
                hotbarIcons[i].enabled = false;

                hotbarCounts[i] = EmberUI.Label(slot, "", EmberTheme.BodyFont, 16, Color.white, TextAnchor.LowerRight,
                                                Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8, 4));
                hotbarCounts[i].fontStyle = FontStyle.Bold;
                hotbarCounts[i].raycastTarget = false;

                var key = EmberUI.Label(slot, (i + 1).ToString(), EmberTheme.BodyFont, 11, EmberTheme.TextMute, TextAnchor.UpperLeft,
                                        Vector2.zero, Vector2.one, new Vector2(7, -18), new Vector2(24, -4));
                key.raycastTarget = false;
            }
        }

        public void SetVisible(bool visible)
        {
            if (canvas) canvas.gameObject.SetActive(visible && !Hidden);
        }

        /// <summary>Fresh state when a world is (re)entered.</summary>
        public void Reset(bool hidden)
        {
            Hidden = hidden;
            if (canvas) canvas.gameObject.SetActive(!hidden);
        }

        public void ToggleHidden()
        {
            Hidden = !Hidden;
            if (canvas) canvas.gameObject.SetActive(!Hidden);
        }

        public void Update()
        {
            if (canvas == null || !canvas.gameObject.activeSelf) return;
            if (game.Session == null) return;

            var data = game.Session.Data;
            if (data != null)
            {
                double clockMinutes = data.clock;
                int day = Mathf.FloorToInt((float)(clockMinutes / 1440.0)) + 1;
                double hour = (clockMinutes / 60.0) % 24.0;
                int hh = Mathf.FloorToInt((float)hour);
                int mm = Mathf.FloorToInt((float)((hour - hh) * 60.0));
                string weather = WeatherName();
                if (clock) clock.text = "День " + day + " · " + hh.ToString("00") + ":" + mm.ToString("00") + " · " + weather;

                var player = game.Session.Player;
                if (player && coords)
                {
                    Vector3 p = player.transform.position;
                    coords.text = "X " + Mathf.RoundToInt(p.x) + " · Y " + Mathf.RoundToInt(p.y) + " · Z " + Mathf.RoundToInt(p.z);
                }
            }

            RefreshVitals();
            RefreshHotbar();
            RefreshNotice();
        }

        string WeatherName()
        {
            var session = game.Session;
            if (session == null || session.Weather == null) return "Ясно";
            switch (session.Weather.Sample.Kind)
            {
                case WeatherKind.Cloudy: return "Облачно";
                case WeatherKind.Rain: return "Дождь";
                case WeatherKind.Snow: return "Снег";
                case WeatherKind.Storm: return "Гроза";
                default: return "Ясно";
            }
        }

        void RefreshVitals()
        {
            var v = game.Session != null ? game.Session.Vitals : null;
            if (v == null) return;
            SetFill(healthFill, v.health / 100f);
            SetFill(hungerFill, v.hunger / 100f);
            SetFill(tempFill, Mathf.InverseLerp(30f, 41f, v.temperature));
            SetFill(staminaFill, v.stamina / 100f);
        }

        static void SetFill(Image fill, float value)
        {
            if (!fill) return;
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void RefreshHotbar()
        {
            var inv = game.Session != null ? game.Session.Inventory : null;
            if (inv == null) return;
            bool changed = inv.revision != lastRevision || inv.selected != lastSelected;
            lastRevision = inv.revision;
            lastSelected = inv.selected;
            if (!changed) return;

            for (int i = 0; i < hotbarSlots.Length; i++)
            {
                var stack = inv.slots[i];
                bool has = stack != null && stack.count > 0 && Items.Exists(stack.item);
                if (hotbarSlots[i])
                {
                    hotbarSlots[i].color = inv.selected == i ? EmberTheme.Hex(0xff7a18, .28f) : EmberTheme.Hex(0xffffff, .07f);
                }
                if (hotbarIcons[i])
                {
                    hotbarIcons[i].enabled = has;
                    if (has)
                    {
                        var tex = Resources.Load<Texture2D>("Generated/Icons/Item" + stack.item);
                        if (!tex) tex = Resources.Load<Texture2D>("VoxelIcons/Item" + stack.item);
                        if (hotbarIcons[i].texture != tex) hotbarIcons[i].texture = tex;
                    }
                }
                if (hotbarCounts[i]) hotbarCounts[i].text = has && stack.count > 1 ? stack.count.ToString() : "";
            }

            if (selectedName)
            {
                var active = inv.slots[Mathf.Clamp(inv.selected, 0, 8)];
                selectedName.text = active != null && active.count > 0 && Items.Exists(active.item) ? Items.Get(active.item).Name : "";
            }
        }

        void RefreshNotice()
        {
            if (notice == null || game.Session == null) return;
            string text = game.Session.Notice ?? "";
            if (text != lastNotice)
            {
                lastNotice = text;
                noticeUntil = Time.realtimeSinceStartup + 4f;
            }
            float left = noticeUntil - Time.realtimeSinceStartup;
            float alpha = left > 1f ? 1f : Mathf.Clamp01(left);
            notice.text = text;
            notice.color = new Color(EmberTheme.Text.r, EmberTheme.Text.g, EmberTheme.Text.b, alpha);
        }
    }
}
