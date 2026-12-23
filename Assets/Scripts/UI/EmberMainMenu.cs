using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using LestingCraft.Gameplay;
using LestingCraft.Networking;
using LestingCraft.Presentation;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// The menu shell from the concept: a permanent sidebar with six destinations and a
    /// content panel that swaps between Главная / Одиночная игра / Мультиплеер /
    /// Магазин / Настройки / Профиль. Every screen is wired to real game state —
    /// saves, the server book, visual settings — nothing is a static mock.
    /// </summary>
    public sealed class EmberMainMenu
    {
        readonly PrototypeGame game;
        readonly EmberSettingsPanel settings;

        Canvas canvas;
        GameObject root, contentHost, topbar;
        readonly Dictionary<string, GameObject> screens = new Dictionary<string, GameObject>();
        readonly List<NavEntry> nav = new List<NavEntry>();
        GameObject backButton;
        Text versionLabel;
        string screen = "home";

        // single player
        Text saveName, saveMeta, saveNote, presetNote;
        InputField seedInput;
        Button continueButton, createButton, deleteButton;
        readonly Button[] modeButtons = new Button[3];

        // multiplayer
        RectTransform serverList, worldList;
        InputField addressInput, quickInput;
        Text serverStatus, worldStatus;
        readonly List<PublicServer> worlds = new List<PublicServer>();
        int selectedServer = -1, selectedWorld = -1;
        EmberTabs multiTabs;
        string multiTab = "Серверы";

        // profile
        Text profileSaveText, profileStatsText;

        sealed class NavEntry
        {
            public string key;
            public Image bg;
            public RawImage icon;
            public Text label;
            public Button button;
        }

        public string CurrentScreen { get { return screen; } }

        public EmberMainMenu(PrototypeGame game)
        {
            this.game = game;
            settings = new EmberSettingsPanel(game);
        }

        public EmberSettingsPanel Settings { get { return settings; } }

        // ---------------------------------------------------------------- build

        public void Build()
        {
            canvas = new GameObject("EmberMenu").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.overrideSorting = true;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            if (!UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>())
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            root = EmberUI.Rect(canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            root.name = "MenuRoot";

            // readability shield: dark on the left where the sidebar lives, clear on the right
            var shield = EmberUI.Rect(root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var shieldImage = shield.gameObject.AddComponent<Image>();
            shieldImage.sprite = EmberTheme.HorizontalGradient(EmberTheme.Hex(0x070506, .97f), EmberTheme.Hex(0x070506, .22f));
            shieldImage.color = Color.white;
            shieldImage.raycastTarget = false;
            EmberUI.Flat(root.transform, EmberTheme.Hex(0x070506, .35f)).raycastTarget = false;

            BuildSidebar();
            contentHost = EmberUI.Rect(root.transform, Vector2.zero, Vector2.one, new Vector2(246, 0), Vector2.zero).gameObject;
            BuildTopbar();

            BuildHome();
            BuildSingle();
            BuildMulti();
            BuildShop();
            BuildSettingsScreen();
            BuildProfile();

            Show("home");
        }

        void BuildSidebar()
        {
            var bar = EmberUI.Rect(root.transform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(246, 0));
            bar.gameObject.name = "Sidebar";

            // brand
            var brand = EmberUI.Rect(bar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -96), new Vector2(-12, -28));
            var cube = EmberUI.Rect(brand, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, -26), new Vector2(52, 26));
            var diamond = cube.gameObject.AddComponent<Image>();
            diamond.sprite = EmberTheme.Rounded;
            diamond.type = Image.Type.Sliced;
            diamond.color = EmberTheme.Accent;
            diamond.raycastTarget = false;
            EmberUI.Icon(cube, "blocks", EmberTheme.Hex(0x2b0d00), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-18, -18), new Vector2(18, 18));
            var nameLabel = EmberUI.Label(brand, "LestingCraft", EmberTheme.TitleFont, 22, EmberTheme.Text, TextAnchor.UpperLeft,
                                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(64, -34), new Vector2(0, 0));
            nameLabel.fontStyle = FontStyle.Bold;
            EmberUI.Label(brand, "New Era", EmberTheme.BodyFont, 16, EmberTheme.Accent, TextAnchor.LowerLeft,
                          new Vector2(0, 0), new Vector2(1, 0), new Vector2(64, 2), new Vector2(0, 24));

            string[] keys = { "home", "single", "multi", "shop", "settings", "profile" };
            string[] labels = { "Главная", "Одиночная игра", "Мультиплеер", "Магазин", "Настройки", "Профиль" };
            string[] icons = { "home", "play", "globe", "bag", "gear", "users" };

            float y = -120f;
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var rt = EmberUI.Rect(bar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, y - 42), new Vector2(-10, y));
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = EmberTheme.Rounded;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(0, 0, 0, 0);
                var button = rt.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                var cb = button.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
                cb.pressedColor = new Color(.85f, .85f, .85f, 1f);
                cb.fadeDuration = .08f;
                button.colors = cb;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Show(key));

                var icon = EmberUI.Icon(rt, icons[i], EmberTheme.Text, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -9), new Vector2(32, 9));
                var label = EmberUI.Label(rt, labels[i], EmberTheme.BodyFont, 19, EmberTheme.Text, TextAnchor.MiddleLeft,
                                          new Vector2(0, 0), new Vector2(1, 1), new Vector2(44, 0), new Vector2(-8, 0));
                label.fontStyle = FontStyle.Bold;
                nav.Add(new NavEntry { key = key, bg = bg, icon = icon, label = label, button = button });
                y -= 46f;
            }

            versionLabel = EmberUI.Label(bar, "Версия 1.0.0", EmberTheme.BodyFont, 12, EmberTheme.TextMute, TextAnchor.LowerLeft,
                                         new Vector2(0, 0), new Vector2(1, 0), new Vector2(26, 18), new Vector2(-12, 40));

            var back = EmberUI.Rect(bar, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 46), new Vector2(-10, 80));
            var backBg = back.gameObject.AddComponent<Image>();
            backBg.sprite = EmberTheme.Rounded; backBg.type = Image.Type.Sliced;
            backBg.color = new Color(0, 0, 0, 0);
            var backButtonComponent = back.gameObject.AddComponent<Button>();
            backButtonComponent.targetGraphic = backBg;
            backButtonComponent.navigation = new Navigation { mode = Navigation.Mode.None };
            backButtonComponent.onClick.AddListener(() => Show("home"));
            EmberUI.Icon(back, "back", EmberTheme.TextDim, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -8), new Vector2(26, 8));
            EmberUI.Label(back, "Вернуться", EmberTheme.BodyFont, 15, EmberTheme.TextDim, TextAnchor.MiddleLeft,
                           new Vector2(0, 0), new Vector2(1, 1), new Vector2(34, 0), new Vector2(-6, 0));
            backButton = back.gameObject;
        }

        void BuildTopbar()
        {
            topbar = EmberUI.Rect(contentHost.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -66), new Vector2(-16, -6)).gameObject;
            topbar.name = "Topbar";

            var chip = EmberUI.Round(topbar.transform, EmberTheme.Hex(0xffffff, .06f),
                                     new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-742, -22), new Vector2(-470, 22));
            chip.raycastTarget = true;
            var chipButton = chip.gameObject.AddComponent<Button>();
            chipButton.targetGraphic = chip;
            chipButton.onClick.AddListener(() => Show("profile"));
            chipButton.navigation = new Navigation { mode = Navigation.Mode.None };
            var face = EmberUI.Rect(chip.transform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, -16), new Vector2(40, 16));
            var faceImage = face.gameObject.AddComponent<RawImage>();
            faceImage.texture = EmberSkin.Texture;
            faceImage.uvRect = new Rect(8f / 64f, 1f - 16f / 64f, 8f / 64f, 8f / 64f);
            faceImage.raycastTarget = false;
            var nick = EmberUI.Label(chip.transform, "Игрок", EmberTheme.BodyFont, 15, EmberTheme.Text, TextAnchor.UpperLeft,
                                     new Vector2(0, 1), new Vector2(1, 1), new Vector2(48, -16), new Vector2(-10, 0));
            nick.fontStyle = FontStyle.Bold;
            EmberUI.Label(chip.transform, "Локальный профиль", EmberTheme.BodyFont, 12, EmberTheme.TextMute, TextAnchor.LowerLeft,
                          new Vector2(0, 0), new Vector2(1, 0), new Vector2(48, 3), new Vector2(-10, 22));

            EmberUI.IconButton(topbar.transform, "close", () => game.QuitGame(),
                               new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-40, -15), new Vector2(-10, 15), EmberTheme.TextDim);
            EmberUI.IconButton(topbar.transform, "search", () => Show("multi"),
                               new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-78, -15), new Vector2(-48, 15), EmberTheme.TextDim);
        }

        // ---------------------------------------------------------------- screens

        GameObject Panel(string key)
        {
            var container = EmberUI.Rect(contentHost.transform, Vector2.zero, Vector2.one, new Vector2(6, 16), new Vector2(-16, -72)).gameObject;
            container.name = "Screen_" + key;
            var panel = EmberUI.Rect(container.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            panel.name = "Panel";
            var border = EmberUI.Round(panel.transform, EmberTheme.Line, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            border.raycastTarget = false;
            EmberUI.Round(panel.transform, EmberTheme.Hex(0x140f12, .93f), Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1), true);
            screens[key] = container;
            container.SetActive(false);
            return panel;
        }

        RectTransform PanelHeader(GameObject panel, string icon, string title, string screenKey)
        {
            var head = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -68), new Vector2(0, 0));
            EmberUI.Icon(head, icon, EmberTheme.Text, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(24, -11), new Vector2(46, 11));
            var label = EmberUI.Label(head, title, EmberTheme.TitleFont, 22, EmberTheme.Text, TextAnchor.MiddleLeft,
                                      new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(56, -18), new Vector2(-260, 18));
            label.fontStyle = FontStyle.Bold;
            EmberUI.Flat(panel.transform, EmberTheme.LineSoft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -69), new Vector2(0, -68));
            return head;
        }

        void BuildHome()
        {
            var container = EmberUI.Rect(contentHost.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            container.name = "Screen_home";
            screens["home"] = container;

            var hero = EmberUI.Rect(container.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(64, 90), new Vector2(-420, -110));
            var title = EmberUI.Label(hero, "Новая эра", EmberTheme.TitleFont, 62, EmberTheme.Text, TextAnchor.LowerLeft,
                                      new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, 26), new Vector2(0, 130));
            title.fontStyle = FontStyle.Bold;
            EmberUI.Label(hero, "начинается здесь.", EmberTheme.TitleFont, 46, EmberTheme.Accent, TextAnchor.UpperLeft,
                          new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -84), new Vector2(0, 24));
            EmberUI.Primary(hero, "Играть", () => game.ContinueOffline(),
                            new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, -186), new Vector2(260, -126), 22, "play");

            EmberUI.Label(container.transform, "Воксельная песочница · кооператив до 8 игроков · Windows и Android",
                          EmberTheme.BodyFont, 14, EmberTheme.TextMute, TextAnchor.LowerLeft,
                          new Vector2(0, 0), new Vector2(1, 0), new Vector2(66, 24), new Vector2(-420, 48));
            EmberUI.Label(container.transform, LocalSave.Exists ? "Сохранение найдено — «Играть» продолжит последний мир"
                                                      : "Сохранений нет — «Играть» создаст новый мир",
                          EmberTheme.BodyFont, 14, EmberTheme.TextDim, TextAnchor.LowerRight,
                          new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 24), new Vector2(-26, 48));
        }

        void BuildSingle()
        {
            var panel = Panel("single");
            PanelHeader(panel, "play", "Одиночная игра", "single");
            var body = EmberUI.Rect(panel.transform, Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -80));

            // left: world list
            var listHost = EmberUI.Rect(body, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, new Vector2(-360, 0));
            RectTransform listContent;
            EmberUI.ScrollList(listHost, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, out listContent, 8f);

            saveName = EmberUI.Label(listContent, "Сохранений нет", EmberTheme.BodyFont, 20, EmberTheme.Text, TextAnchor.MiddleLeft,
                                     new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 0), new Vector2(-18, 0));
            saveName.fontStyle = FontStyle.Bold;
            EmberUI.Layout(saveName.gameObject, 62f);
            saveMeta = EmberUI.Label(listContent, "", EmberTheme.BodyFont, 14, EmberTheme.TextDim, TextAnchor.MiddleLeft,
                                     new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 0), new Vector2(-18, 0));
            EmberUI.Layout(saveMeta.gameObject, 26f);
            saveNote = EmberUI.Label(listContent, "", EmberTheme.BodyFont, 14, EmberTheme.TextMute, TextAnchor.MiddleLeft,
                                     new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 0), new Vector2(-18, 0));
            EmberUI.Layout(saveNote.gameObject, 26f);

            continueButton = EmberUI.Primary(listContent, "Продолжить мир", () => game.ContinueOffline(),
                                             Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 54), 20, "play");
            EmberUI.Layout(continueButton.gameObject, 54f);

            deleteButton = EmberUI.Button(listContent, "Удалить сохранение", Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 46),
                                          () => { LocalSave.Clear(); RefreshSingle(); }, EmberButtonKind.Danger, 16, "trash");
            EmberUI.Layout(deleteButton.gameObject, 46f);

            // right: new world card
            var card = EmberUI.Rect(body, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-340, 0), Vector2.zero);
            EmberUI.Round(card, EmberTheme.Card);
            EmberUI.Label(card, "НОВЫЙ МИР", EmberTheme.BodyFont, 13, EmberTheme.Accent, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -44), new Vector2(-20, -20)).fontStyle = FontStyle.Bold;
            EmberUI.Label(card, "Сид", EmberTheme.BodyFont, 15, EmberTheme.TextDim, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -76), new Vector2(-20, -54));
            seedInput = EmberUI.Input(card.transform, "", "случайный", new Vector2(0, 1), new Vector2(1, 1),
                                      new Vector2(20, -120), new Vector2(-20, -82));

            EmberUI.Label(card, "Режим", EmberTheme.BodyFont, 15, EmberTheme.TextDim, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -152), new Vector2(-20, -130));
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var rt = EmberUI.Rect(card, new Vector2(0, 1), new Vector2(1, 1),
                                      new Vector2(20, -196 - i * 46), new Vector2(-20, -158 - i * 46));
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = EmberTheme.Rounded; bg.type = Image.Type.Sliced;
                bg.color = EmberTheme.Card;
                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => { game.SelectedMode = index; RefreshModeButtons(); });
                EmberUI.Label(rt, GameRules.ModeNames[index], EmberTheme.BodyFont, 17, EmberTheme.Text, TextAnchor.MiddleLeft,
                              new Vector2(0, 0), new Vector2(1, 1), new Vector2(16, 0), new Vector2(-10, 0));
                modeButtons[i] = btn;
            }

            presetNote = EmberUI.Label(card, "", EmberTheme.BodyFont, 13, EmberTheme.TextMute, TextAnchor.LowerLeft,
                                       new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 96), new Vector2(-20, 130));
            createButton = EmberUI.Primary(card, "Создать мир", CreateWorld,
                                           new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 22), new Vector2(-20, 76), 20, "plus");
        }

        void BuildMulti()
        {
            var panel = Panel("multi");
            PanelHeader(panel, "globe", "Мультиплеер", "multi");
            var body = EmberUI.Rect(panel.transform, Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -80));

            var listHost = EmberUI.Rect(body, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, new Vector2(-420, 0));
            multiTabs = new EmberTabs(listHost, new[] { "Серверы", "Добавить", "Быстрый вход" }, multiTab,
                                      key => { multiTab = key; RefreshMulti(); },
                                      new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -44), new Vector2(520, 0));

            var scrollHost = EmberUI.Rect(listHost, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -52));
            EmberUI.ScrollList(scrollHost, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, out serverList, 8f);

            var card = EmberUI.Rect(body, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-400, 0), Vector2.zero);
            EmberUI.Round(card, EmberTheme.Card);
            EmberUI.Label(card, "МИРЫ НА СЕРВЕРЕ", EmberTheme.BodyFont, 13, EmberTheme.Accent, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -44), new Vector2(-20, -20)).fontStyle = FontStyle.Bold;
            var worldScroll = EmberUI.Rect(card, new Vector2(0, 0), new Vector2(1, 1), new Vector2(16, 150), new Vector2(-16, -56));
            EmberUI.ScrollList(worldScroll, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, out worldList, 6f);

            serverStatus = EmberUI.Label(card, "", EmberTheme.BodyFont, 13, EmberTheme.TextDim, TextAnchor.LowerLeft,
                                         new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 118), new Vector2(-20, 142));
            worldStatus = EmberUI.Label(card, "", EmberTheme.BodyFont, 13, EmberTheme.TextMute, TextAnchor.LowerLeft,
                                        new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 96), new Vector2(-20, 118));
            EmberUI.Ghost(card, "Подключиться", JoinSelectedWorld, new Vector2(0, 0), new Vector2(1, 0),
                          new Vector2(20, 36), new Vector2(-20, 86), 18, "arrow");
        }

        void BuildShop()
        {
            var panel = Panel("shop");
            PanelHeader(panel, "bag", "Магазин", "shop");
            var body = EmberUI.Rect(panel.transform, Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -80));

            var note = EmberUI.Rect(body, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 56));
            EmberUI.Round(note, EmberTheme.Hex(0xffa04a, .08f));
            EmberUI.Label(note, "Магазин откроется вместе с релизом: витрина показывает планируемый набор, покупок и платежей в игре нет.",
                          EmberTheme.BodyFont, 15, EmberTheme.TextDim, TextAnchor.MiddleLeft,
                          new Vector2(0, 0), new Vector2(1, 1), new Vector2(18, 0), new Vector2(-18, 0));

            string[] names = { "Премиум+", "Набор V.I.P.", "Косметика «Огненный дракон»", "Набор плащей" };
            string[] prices = { "299 ₽", "499 ₽", "149 ₽", "199 ₽" };
            string[] icons = { "trophy", "star", "flame", "shield" };
            string[] badges = { "Жет", "New", "−25 %", "" };

            float cardW = 320f, cardH = 300f, gap = 16f;
            for (int i = 0; i < names.Length; i++)
            {
                var card = EmberUI.Rect(body, new Vector2(0, 1), new Vector2(0, 1),
                                        new Vector2(i * (cardW + gap), -cardH - 72), new Vector2(i * (cardW + gap) + cardW, -72));
                EmberUI.Round(card, EmberTheme.Card);
                var art = EmberUI.Rect(card, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -172), new Vector2(0, 0));
                EmberUI.Round(art, EmberTheme.Hex(0xff7a18, .10f));
                EmberUI.Icon(art, icons[i], EmberTheme.AccentHi, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-42, -42), new Vector2(42, 42));
                if (badges[i].Length > 0)
                {
                    var badge = EmberUI.Round(art, EmberTheme.Accent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -34), new Vector2(86, -12));
                    EmberUI.Label(badge.transform, badges[i], EmberTheme.BodyFont, 12, Color.white, TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
                }
                EmberUI.Label(card, names[i], EmberTheme.BodyFont, 17, EmberTheme.Text, TextAnchor.UpperLeft,
                              new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 96), new Vector2(-12, 144)).fontStyle = FontStyle.Bold;
                EmberUI.Label(card, prices[i], EmberTheme.TitleFont, 20, EmberTheme.Text, TextAnchor.LowerLeft,
                              new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 20), new Vector2(120, 56)).fontStyle = FontStyle.Bold;
                var soon = EmberUI.Ghost(card, "Скоро", null, new Vector2(1, 0), new Vector2(1, 0),
                                         new Vector2(-116, 20), new Vector2(-16, 56), 15);
                soon.interactable = false;
            }
        }

        void BuildSettingsScreen()
        {
            var panel = Panel("settings");
            PanelHeader(panel, "gear", "Настройки", "settings");
            var host = EmberUI.Rect(panel.transform, Vector2.zero, Vector2.one, new Vector2(24, 20), new Vector2(-24, -84));
            settings.Build(host);
        }

        void BuildProfile()
        {
            var panel = Panel("profile");
            PanelHeader(panel, "users", "Профиль", "profile");
            var body = EmberUI.Rect(panel.transform, Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -80));

            // card 1: player + model
            var left = EmberUI.Rect(body, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(420, 0));
            EmberUI.Round(left, EmberTheme.Card);
            EmberPlayerPreview.Create(left, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -376), new Vector2(-16, -16));
            EmberUI.Label(left, "Игрок", EmberTheme.TitleFont, 20, EmberTheme.Text, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -420), new Vector2(-18, -390)).fontStyle = FontStyle.Bold;
            EmberUI.Label(left, "Локальный профиль · без аккаунта", EmberTheme.BodyFont, 14, EmberTheme.TextMute, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -442), new Vector2(-18, -422));
            EmberUI.Label(left, "Скин: классическая раскладка 64×64\nПалитра: тёплый камень, зелёная рубаха",
                          EmberTheme.BodyFont, 14, EmberTheme.TextDim, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -486), new Vector2(-18, -446));

            // card 2: save / world stats
            var mid = EmberUI.Rect(body, new Vector2(0, 0), new Vector2(0, 1), new Vector2(436, 0), new Vector2(880, 0));
            EmberUI.Round(mid, EmberTheme.Card);
            EmberUI.Label(mid, "СОХРАНЕНИЕ", EmberTheme.BodyFont, 13, EmberTheme.Accent, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -44), new Vector2(-20, -20)).fontStyle = FontStyle.Bold;
            profileSaveText = EmberUI.Label(mid, "", EmberTheme.BodyFont, 15, EmberTheme.Text, TextAnchor.UpperLeft,
                                            new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -220), new Vector2(-20, -50));
            profileSaveText.lineSpacing = 1.25f;
            profileStatsText = EmberUI.Label(mid, "", EmberTheme.BodyFont, 14, EmberTheme.TextDim, TextAnchor.UpperLeft,
                                             new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -430), new Vector2(-20, -232));
            profileStatsText.lineSpacing = 1.3f;

            // card 3: shortcuts
            var right = EmberUI.Rect(body, new Vector2(0, 0), new Vector2(0, 1), new Vector2(896, 0), new Vector2(1280, 0));
            EmberUI.Round(right, EmberTheme.Card);
            EmberUI.Label(right, "БЫСТРЫЕ ДЕЙСТВИЯ", EmberTheme.BodyFont, 13, EmberTheme.Accent, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -44), new Vector2(-20, -20)).fontStyle = FontStyle.Bold;
            EmberUI.Ghost(right, "Продолжить мир", () => game.ContinueOffline(), new Vector2(0, 1), new Vector2(1, 1),
                          new Vector2(20, -110), new Vector2(-20, -58), 18, "play");
            EmberUI.Ghost(right, "Новый мир", () => game.PlayNewWorld(Guid.NewGuid().GetHashCode()), new Vector2(0, 1), new Vector2(1, 1),
                          new Vector2(20, -172), new Vector2(-20, -120), 18, "plus");
            EmberUI.Ghost(right, "Настройки", () => Show("settings"), new Vector2(0, 1), new Vector2(1, 1),
                          new Vector2(20, -234), new Vector2(-20, -182), 18, "gear");
            EmberUI.Ghost(right, "Выход из игры", () => game.QuitGame(), new Vector2(0, 1), new Vector2(1, 1),
                          new Vector2(20, -296), new Vector2(-20, -244), 18, "exit");
        }

        // ------------------------------------------------------------------ state

        public void Show(string key)
        {
            if (!screens.ContainsKey(key)) key = "home";
            screen = key;
            foreach (var pair in screens) pair.Value.SetActive(pair.Key == key);
            if (topbar) topbar.SetActive(key == "home");
            if (backButton) backButton.SetActive(key != "home");
            if (versionLabel) versionLabel.gameObject.SetActive(key == "home");
            foreach (var entry in nav)
            {
                bool active = entry.key == key;
                if (entry.bg)
                {
                    if (active)
                    {
                        entry.bg.sprite = EmberTheme.AmberActive;
                        entry.bg.type = Image.Type.Simple;
                        entry.bg.color = Color.white;
                    }
                    else
                    {
                        entry.bg.sprite = EmberTheme.Rounded;
                        entry.bg.type = Image.Type.Sliced;
                        entry.bg.color = new Color(0, 0, 0, 0);
                    }
                }
                if (entry.label) entry.label.color = active ? Color.white : EmberTheme.Text;
                if (entry.icon) entry.icon.color = active ? Color.white : EmberTheme.TextDim;
            }
            if (key == "single") RefreshSingle();
            if (key == "multi") RefreshMulti();
            settings.Show(key == "settings");
            if (key == "settings") settings.Refresh();
            if (key == "profile") RefreshProfile();
        }

        public void SetVisible(bool visible)
        {
            if (canvas) canvas.gameObject.SetActive(visible);
            if (visible) Show(screen);
        }

        public GameObject SettingsHost { get { return screens.ContainsKey("settings") ? screens["settings"] : null; } }

        public void Refresh()
        {
            Show(screen);
        }

        // --------------------------------------------------------------- single

        void RefreshSingle()
        {
            var save = LocalSave.Load();
            if (saveName) saveName.text = save != null ? "Мир · сид " + save.seed : "Сохранений нет";
            if (saveMeta)
            {
                if (save == null) saveMeta.text = "Создайте новый мир справа";
                else
                {
                    double hour = (save.clock / 60.0) % 24.0;
                    int hh = Mathf.FloorToInt((float)hour);
                    int mm = Mathf.FloorToInt((float)((hour - hh) * 60.0));
                    int day = Mathf.FloorToInt((float)(save.clock / 1440.0)) + 1;
                    string mode = save.mode >= 0 && save.mode < GameRules.ModeNames.Length ? GameRules.ModeNames[save.mode] : "—";
                    saveMeta.text = mode + " · день " + day + " · " + hh.ToString("00") + ":" + mm.ToString("00")
                                    + " · блоков в мире " + (save.blocks != null ? save.blocks.Length : 0);
                }
            }
            if (saveNote) saveNote.text = save != null ? "Продолжение загружает это сохранение; «Создать мир» начнёт заново." : "";
            if (continueButton) continueButton.interactable = save != null;
            if (deleteButton) deleteButton.interactable = save != null;
            if (presetNote) presetNote.text = VisualSettings.Current != null ? "Пресет графики: " + VisualSettings.Current.Preset : "";
            RefreshModeButtons();
        }

        void RefreshModeButtons()
        {
            for (int i = 0; i < modeButtons.Length; i++)
            {
                if (!modeButtons[i]) continue;
                var image = modeButtons[i].targetGraphic as Image;
                if (image) image.color = game.SelectedMode == i ? EmberTheme.Hex(0xff7a18, .28f) : EmberTheme.Card;
            }
        }

        void CreateWorld()
        {
            int seed;
            string raw = seedInput != null ? seedInput.text.Trim() : "";
            if (!int.TryParse(raw, out seed)) seed = Guid.NewGuid().GetHashCode();
            game.PlayNewWorld(seed);
        }

        // ----------------------------------------------------------------- multi

        void RefreshMulti()
        {
            if (serverList == null) return;
            for (int i = serverList.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(serverList.GetChild(i).gameObject);

            if (multiTab == "Добавить")
            {
                addressInput = EmberUI.Input(serverList, "", "IP:порт, например play.example.com:8787",
                                             Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 46));
                EmberUI.Layout(addressInput.gameObject, 46f);
                var add = EmberUI.Primary(serverList, "Добавить сервер", AddServer, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 48), 18, "plus");
                EmberUI.Layout(add.gameObject, 48f);
                serverStatus = EmberUI.Label(serverList, "", EmberTheme.BodyFont, 14, EmberTheme.TextDim, TextAnchor.MiddleLeft,
                                             Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 28));
                EmberUI.Layout(serverStatus.gameObject, 28f);
            }
            else if (multiTab == "Быстрый вход")
            {
                quickInput = EmberUI.Input(serverList, "", "код комнаты или адрес", Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 46));
                EmberUI.Layout(quickInput.gameObject, 46f);
                var join = EmberUI.Primary(serverList, "Войти", QuickJoin, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 48), 18, "arrow");
                EmberUI.Layout(join.gameObject, 48f);
                serverStatus = EmberUI.Label(serverList, "Код комнаты выдаёт хост мира; адрес — IP:порт сервера комнат.",
                                             EmberTheme.BodyFont, 14, EmberTheme.TextMute, TextAnchor.MiddleLeft,
                                             Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 44));
                EmberUI.Layout(serverStatus.gameObject, 44f);
            }
            else
            {
                var book = game.Servers;
                for (int i = 0; i < book.Count; i++)
                {
                    int index = i;
                    var entry = book.Servers[i];
                    var row = EmberUI.Rect(serverList, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 58));
                    EmberUI.Layout(row.gameObject, 58f);
                    var bg = row.gameObject.AddComponent<Image>();
                    bg.sprite = EmberTheme.Rounded; bg.type = Image.Type.Sliced;
                    bg.color = index == selectedServer ? EmberTheme.Hex(0xff7a18, .16f) : EmberTheme.Card;
                    var btn = row.gameObject.AddComponent<Button>();
                    btn.targetGraphic = bg;
                    btn.navigation = new Navigation { mode = Navigation.Mode.None };
                    btn.onClick.AddListener(() => SelectServer(index));
                    EmberUI.Icon(row, "globe", EmberTheme.TextDim, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -9), new Vector2(32, 9));
                    var label = EmberUI.Label(row, entry.Title, EmberTheme.BodyFont, 17, EmberTheme.Text, TextAnchor.UpperLeft,
                                              new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(44, 0), new Vector2(-100, 12));
                    label.fontStyle = FontStyle.Bold;
                    EmberUI.Label(row, entry.Address, EmberTheme.BodyFont, 13, EmberTheme.TextMute, TextAnchor.LowerLeft,
                                  new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(44, -12), new Vector2(-100, 2));
                    var remove = EmberUI.IconButton(row, "trash", () => RemoveServer(index),
                                                    new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-42, -13), new Vector2(-16, 13), EmberTheme.TextDim);
                    remove.name = "Remove";
                }
                if (book.Count == 0)
                {
                    var empty = EmberUI.Label(serverList, "Серверов пока нет — добавьте адрес на вкладке «Добавить».",
                                              EmberTheme.BodyFont, 15, EmberTheme.TextMute, TextAnchor.MiddleLeft,
                                              Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 40));
                    EmberUI.Layout(empty.gameObject, 40f);
                }
            }

            RefreshWorlds();
        }

        void SelectServer(int index)
        {
            selectedServer = index;
            worlds.Clear();
            selectedWorld = -1;
            RefreshMulti();
            if (index < 0 || index >= game.Servers.Count) return;
            var entry = game.Servers.Servers[index];
            if (serverStatus) serverStatus.text = "Запрашиваю список миров…";
            game.BrowseServers(entry,
                list => { worlds.Clear(); if (list != null) worlds.AddRange(list); selectedWorld = -1; RefreshWorlds(); },
                error => { if (serverStatus) serverStatus.text = error; });
        }

        void RefreshWorlds()
        {
            if (worldList == null) return;
            for (int i = worldList.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(worldList.GetChild(i).gameObject);
            for (int i = 0; i < worlds.Count; i++)
            {
                int index = i;
                var world = worlds[i];
                var row = EmberUI.Rect(worldList, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 46));
                EmberUI.Layout(row.gameObject, 46f);
                var bg = row.gameObject.AddComponent<Image>();
                bg.sprite = EmberTheme.Rounded; bg.type = Image.Type.Sliced;
                bg.color = index == selectedWorld ? EmberTheme.Hex(0xff7a18, .18f) : EmberTheme.Card;
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => { selectedWorld = index; RefreshWorlds(); });
                var label = EmberUI.Label(row, world.name + "  ·  " + world.PopulationText, EmberTheme.BodyFont, 15,
                                          EmberTheme.Text, TextAnchor.MiddleLeft,
                                          new Vector2(0, 0), new Vector2(1, 1), new Vector2(14, 0), new Vector2(-10, 0));
                label.fontStyle = FontStyle.Bold;
                if (worldStatus) worldStatus.text = worlds.Count == 0 ? "На сервере нет опубликованных миров." : "Выберите мир и нажмите «Подключиться».";
            }
        }

        void AddServer()
        {
            string host, error;
            int port;
            string raw = addressInput != null ? addressInput.text : "";
            if (!ServerAddressRules.TryParse(raw, "", out host, out port, out error))
            {
                if (serverStatus) serverStatus.text = error;
                return;
            }
            var entry = new ServerAddress { name = ServerAddressRules.SuggestName(host), host = host, port = port };
            game.Servers.Add(entry);
            game.SaveServers();
            multiTab = "Серверы";
            if (multiTabs != null) multiTabs.Set("Серверы");
            selectedServer = game.Servers.Count - 1;
            RefreshMulti();
            SelectServer(selectedServer);
        }

        void RemoveServer(int index)
        {
            if (index < 0 || index >= game.Servers.Count) return;
            game.Servers.RemoveAt(index);
            game.SaveServers();
            selectedServer = -1;
            worlds.Clear();
            RefreshMulti();
        }

        void JoinSelectedWorld()
        {
            if (selectedServer < 0 || selectedServer >= game.Servers.Count) { if (worldStatus) worldStatus.text = "Сначала выберите сервер."; return; }
            if (selectedWorld < 0 || selectedWorld >= worlds.Count) { if (worldStatus) worldStatus.text = "Сначала выберите мир."; return; }
            var world = worlds[selectedWorld];
            game.JoinPublishedWorld(game.Servers.Servers[selectedServer].Url, world.code, world.name);
        }

        void QuickJoin()
        {
            string raw = quickInput != null ? quickInput.text.Trim() : "";
            if (raw.Length == 0) { if (serverStatus) serverStatus.text = "Введите код комнаты или адрес."; return; }
            game.QuickJoinByCodeOrAddress(raw, error => { if (serverStatus) serverStatus.text = error; });
        }

        // --------------------------------------------------------------- profile

        void RefreshProfile()
        {
            var save = LocalSave.Load();
            if (profileSaveText)
            {
                if (save == null) profileSaveText.text = "Сохранения нет.\nСоздайте мир в разделе «Одиночная игра».";
                else
                {
                    int day = Mathf.FloorToInt((float)(save.clock / 1440.0)) + 1;
                    double hour = (save.clock / 60.0) % 24.0;
                    int hh = Mathf.FloorToInt((float)hour);
                    int mm = Mathf.FloorToInt((float)((hour - hh) * 60.0));
                    string mode = save.mode >= 0 && save.mode < GameRules.ModeNames.Length ? GameRules.ModeNames[save.mode] : "—";
                    profileSaveText.text = "Сид: " + save.seed + "\nРежим: " + mode + "\nДень: " + day
                                           + "\nВремя: " + hh.ToString("00") + ":" + mm.ToString("00")
                                           + "\nБлоков изменено: " + (save.blocks != null ? save.blocks.Length : 0)
                                           + "\nВерсия контента: " + save.contentVersion;
                }
            }
            if (profileStatsText)
            {
                profileStatsText.text = VisualSettings.Current != null
                    ? "Графика: пресет " + VisualSettings.Current.Preset
                      + "\nДальность: " + VisualSettings.Current.ViewDistance + " чанк."
                      + "\nFOV: " + Mathf.RoundToInt(VisualSettings.Current.FieldOfView) + "°"
                      + "\nЧувствительность: " + VisualSettings.Current.Sensitivity.ToString("0.00")
                      + "\nПостобработка: " + (VisualSettings.Current.PostEffects ? "вкл" : "выкл")
                      + "\nSSAO: " + (VisualSettings.Current.AmbientOcclusion ? "вкл" : "выкл")
                    : "";
            }
        }
    }
}
