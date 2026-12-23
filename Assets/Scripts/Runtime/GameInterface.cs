using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Owns every piece of interface: main menu shell, HUD, ESC pause menu and the
    /// inventory. Kept as a thin coordinator — the real work lives in the
    /// Ember* builders under Assets/Scripts/UI, so this file stays readable.
    /// </summary>
    public sealed class GameInterface
    {
        readonly PrototypeGame game;

        EmberMainMenu menu;
        EmberHud hud;
        EmberPauseMenu pause;
        EmberInventory inventory;

        Canvas settingsCanvas;
        GameObject settingsHost;
        bool pauseSettings;

        public GameInterface(PrototypeGame owner) { game = owner; }

        public bool InventoryOpen { get { return inventory != null && inventory.Open; } }

        // ------------------------------------------------------------------ build

        public void Build()
        {
            menu = new EmberMainMenu(game);
            menu.Build();

            hud = new EmberHud(game);
            hud.Build();

            pause = new EmberPauseMenu(game);
            pause.Build();

            inventory = new EmberInventory(game);
            inventory.Build();

            BuildPauseSettings();

            pause.onResume = () => SetPaused(false);
            pause.onInventory = () => { SetPaused(false); inventory.SetOpen(true); };
            pause.onSettings = OpenPauseSettings;
            pause.onSave = SaveFromPause;
            pause.onQuit = () => { SaveFromPause(); game.ReturnToMenu(); };
        }

        void BuildPauseSettings()
        {
            settingsCanvas = new GameObject("EmberPauseSettings").AddComponent<Canvas>();
            settingsCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            settingsCanvas.sortingOrder = 340;
            settingsCanvas.overrideSorting = true;
            var scaler = settingsCanvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            settingsCanvas.gameObject.AddComponent<GraphicRaycaster>();

            var root = EmberUI.Rect(settingsCanvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            root.name = "PauseSettingsRoot";
            EmberUI.Flat(root.transform, EmberTheme.Scrim, true);

            var card = EmberUI.Rect(root.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                                    new Vector2(-620, -380), new Vector2(620, 380)).gameObject;
            card.name = "PauseSettingsCard";
            var border = EmberUI.Round(card.transform, EmberTheme.Line, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            border.raycastTarget = false;
            EmberUI.Round(card.transform, EmberTheme.Panel, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1), true);

            var head = EmberUI.Rect(card.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -68), new Vector2(0, 0));
            EmberUI.Icon(head, "gear", EmberTheme.AccentHi, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(26, -12), new Vector2(50, 12));
            var title = EmberUI.Label(head, "Настройки", EmberTheme.TitleFont, 24, EmberTheme.Text, TextAnchor.MiddleLeft,
                                      new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(60, -18), new Vector2(-80, 18));
            title.fontStyle = FontStyle.Bold;
            EmberUI.IconButton(head, "back", ClosePauseSettings,
                               new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-56, -18), new Vector2(-20, 18));
            EmberUI.Flat(card.transform, EmberTheme.LineSoft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -69), new Vector2(0, -68));

            var host = EmberUI.Rect(card.transform, Vector2.zero, Vector2.one, new Vector2(26, 26), new Vector2(-26, -82)).gameObject;
            host.name = "PauseSettingsHost";
            settingsHost = host;

            settingsCanvas.gameObject.SetActive(false);
        }

        // -------------------------------------------------------------- lifecycle

        public void ShowMenu(bool show)
        {
            CloseOverlays();

            if (show)
            {
                game.paused = true;
                Time.timeScale = 1f;
                menu.SetVisible(true);
                RestoreMenuSettings();
                menu.Refresh();
                hud.SetVisible(false);
                game.SetCursor(false);
                var camera = Camera.main;
                if (camera && game.MenuCameraRig)
                {
                    camera.transform.SetParent(game.MenuCameraRig, false);
                    camera.transform.localPosition = Vector3.zero;
                    camera.transform.localRotation = Quaternion.identity;
                }
            }
            else
            {
                menu.SetVisible(false);
                hud.SetVisible(game.InWorld);
                Time.timeScale = 1f;
            }
        }

        public void OnEnteredWorld()
        {
            CloseOverlays();
            game.paused = false;
            Time.timeScale = 1f;
            menu.SetVisible(false);
            hud.Reset(false);
            game.SetCursor(true);
            var camera = Camera.main;
            if (camera && camera.transform.parent == game.MenuCameraRig) camera.transform.SetParent(null, false);
        }

        public void OnLeftWorld()
        {
            CloseOverlays();
            hud.SetVisible(false);
            Time.timeScale = 1f;
            game.paused = true;
        }

        void CloseOverlays()
        {
            if (inventory != null) inventory.SetOpen(false);
            if (pause != null) pause.SetVisible(false);
            if (settingsCanvas) settingsCanvas.gameObject.SetActive(false);
            pauseSettings = false;
        }

        // ------------------------------------------------------------------ pause

        public void TogglePause()
        {
            if (inventory != null && inventory.Open) { inventory.SetOpen(false); return; }
            if (!game.InWorld) return;
            SetPaused(!game.paused);
        }

        public void SetPaused(bool paused)
        {
            game.paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (paused && pauseSettings) ClosePauseSettings();
            pause.SetVisible(paused);
            hud.SetVisible(!paused && game.InWorld);
            if (paused) pause.Refresh();
            game.SetCursor(!paused);
        }

        void SaveFromPause()
        {
            if (game.Session == null) return;
            game.Session.Checkpoint();
            game.Session.Notice = "Мир сохранён";
            pause.Refresh();
        }

        void OpenPauseSettings()
        {
            pauseSettings = true;
            pause.SetVisible(false);
            settingsCanvas.gameObject.SetActive(true);
            menu.Settings.Reparent(settingsHost.transform);
            menu.Settings.Show(true);
            menu.Settings.Refresh();
        }

        void ClosePauseSettings()
        {
            pauseSettings = false;
            if (settingsCanvas) settingsCanvas.gameObject.SetActive(false);
            RestoreMenuSettings();
            if (game.InWorld && game.paused)
            {
                pause.SetVisible(true);
                pause.Refresh();
            }
        }

        void RestoreMenuSettings()
        {
            if (menu == null) return;
            var host = menu.SettingsHost;
            if (host != null) menu.Settings.Reparent(host.transform);
            menu.Settings.Show(menu.CurrentScreen == "settings");
        }

        // ------------------------------------------------------------------- tick

        public void Update()
        {
            var keyboard = Keyboard.current;

            if (inventory != null && inventory.Open)
            {
                if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                    inventory.SetOpen(false);
                inventory.Update();
                return;
            }

            if (game.InWorld && !game.paused)
            {
                hud.Update();
                if (keyboard != null)
                {
                    if (keyboard.eKey.wasPressedThisFrame) inventory.SetOpen(true);
                    else if (keyboard.f1Key.wasPressedThisFrame) hud.ToggleHidden();
                }
            }

            if (pause != null && pause.Visible) pause.Refresh();
        }
    }
}
