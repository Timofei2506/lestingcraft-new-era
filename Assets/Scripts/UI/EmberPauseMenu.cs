using System;
using UnityEngine;
using UnityEngine.UI;
using LestingCraft.Gameplay;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Esc menu: the world stays visible (blurred by the game) behind a two-column card.
    /// Left = actions in order of importance, right = session context and key hints.
    /// </summary>
    public sealed class EmberPauseMenu
    {
        readonly PrototypeGame game;

        Canvas canvas;
        Text worldLine, sessionTime;
        Text[] statValues;

        public Action onResume, onInventory, onSettings, onSave, onQuit;

        public bool Visible { get; private set; }

        public EmberPauseMenu(PrototypeGame game) { this.game = game; }

        public void Build()
        {
            canvas = new GameObject("EmberPause").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            canvas.overrideSorting = true;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            var root = EmberUI.Rect(canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            root.name = "PauseRoot";
            EmberUI.Flat(root.transform, EmberTheme.Scrim, true);

            var card = EmberUI.Rect(root.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                                    new Vector2(-460, -280), new Vector2(460, 280)).gameObject;
            card.name = "PauseCard";
            var border = EmberUI.Round(card.transform, EmberTheme.Line, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            border.raycastTarget = false;
            var fill = EmberUI.Round(card.transform, EmberTheme.Panel, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1), true);
            fill.raycastTarget = true;

            // ---- left: actions
            var left = EmberUI.Rect(card.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-340, 0));
            EmberUI.Label(left, "ИГРА ПРИОСТАНОВЛЕНА", EmberTheme.BodyFont, 13, EmberTheme.Accent, TextAnchor.UpperLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -50), new Vector2(-30, -26)).fontStyle = FontStyle.Bold;
            var title = EmberUI.Label(left, "Пауза", EmberTheme.TitleFont, 40, EmberTheme.Text, TextAnchor.UpperLeft,
                                      new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -98), new Vector2(-30, -52));
            title.fontStyle = FontStyle.Bold;
            worldLine = EmberUI.Label(left, "", EmberTheme.BodyFont, 16, EmberTheme.TextDim, TextAnchor.UpperLeft,
                                      new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -128), new Vector2(-30, -102));

            float y = -156f, h = 52f, step = 60f;
            EmberUI.Primary(left, "Продолжить", () => { if (onResume != null) onResume(); },
                            new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - h), new Vector2(-30, y), 22, "play");
            EmberUI.Ghost(left, "Инвентарь", () => { if (onInventory != null) onInventory(); },
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - step - h), new Vector2(-30, y - step), 20, "bag");
            EmberUI.Ghost(left, "Настройки", () => { if (onSettings != null) onSettings(); },
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - 2 * step - h), new Vector2(-30, y - 2 * step), 20, "gear");
            EmberUI.Ghost(left, "Сохранить мир", () => { if (onSave != null) onSave(); },
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - 3 * step - h), new Vector2(-30, y - 3 * step), 20, "save");
            EmberUI.Button(left, "Сохранить и выйти", new Vector2(0, 1), new Vector2(1, 1),
                           new Vector2(30, y - 4 * step - h), new Vector2(-30, y - 4 * step),
                           () => { if (onQuit != null) onQuit(); }, EmberButtonKind.Danger, 20, "exit");

            EmberUI.Label(left, "v1.0 · прогресс сохраняется автоматически", EmberTheme.BodyFont, 14, EmberTheme.TextMute,
                          TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 22), new Vector2(-30, 46));

            // ---- right: session context
            var right = EmberUI.Rect(card.transform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-340, 0), new Vector2(0, 0));
            EmberUI.Round(right, EmberTheme.Hex(0xff7a18, .07f));

            var face = EmberUI.Rect(right, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -92), new Vector2(64, -52));
            var faceImage = face.gameObject.AddComponent<RawImage>();
            faceImage.texture = EmberSkin.Texture;
            faceImage.uvRect = new Rect(8f / 64f, 1f - 16f / 64f, 8f / 64f, 8f / 64f);
            faceImage.raycastTarget = false;

            EmberUI.Label(right, "Игрок", EmberTheme.BodyFont, 17, EmberTheme.Text, TextAnchor.MiddleLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -84), new Vector2(-20, -60)).fontStyle = FontStyle.Bold;
            EmberUI.Label(right, "Локальный профиль", EmberTheme.BodyFont, 13, EmberTheme.TextMute, TextAnchor.MiddleLeft,
                          new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -104), new Vector2(-20, -84));

            string[] keys = { "В сессии", "День мира", "Сохранение", "Сложность" };
            statValues = new Text[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float cx = 24 + (i % 2) * 156;
                float cy = -128 - (i / 2) * 62;
                var box = EmberUI.Rect(right, new Vector2(0, 1), new Vector2(0, 1),
                                       new Vector2(cx, cy - 52), new Vector2(cx + 146, cy));
                EmberUI.Round(box, EmberTheme.Hex(0x000000, .32f));
                EmberUI.Label(box, keys[i], EmberTheme.BodyFont, 12, EmberTheme.TextMute, TextAnchor.UpperLeft,
                              new Vector2(0, 0), new Vector2(1, 1), new Vector2(12, -22), new Vector2(-8, -6));
                statValues[i] = EmberUI.Label(box, "—", EmberTheme.BodyFont, 16, EmberTheme.Text, TextAnchor.LowerLeft,
                                              new Vector2(0, 0), new Vector2(1, 1), new Vector2(12, 8), new Vector2(-8, -22));
                statValues[i].fontStyle = FontStyle.Bold;
            }

            string[] tips = { "ESC — продолжить", "E — инвентарь", "1…9 — слот хотбара", "F1 — скрыть HUD", "F2 — скриншот" };
            for (int i = 0; i < tips.Length; i++)
            {
                EmberUI.Label(right, tips[i], EmberTheme.BodyFont, 13, EmberTheme.TextMute, TextAnchor.LowerLeft,
                              new Vector2(0, 0), new Vector2(1, 0), new Vector2(24, 34 + (tips.Length - 1 - i) * 22), new Vector2(-20, 52 + (tips.Length - 1 - i) * 22));
            }

            canvas.gameObject.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            Visible = visible;
            if (canvas) canvas.gameObject.SetActive(visible);
            if (visible) Refresh();
        }

        public void Refresh()
        {
            if (game.Session == null) return;
            var data = game.Session.Data;
            string mode = data != null && data.mode >= 0 && data.mode < GameRules.ModeNames.Length ? GameRules.ModeNames[data.mode] : "Выживание";
            string place = game.Online ? "Сервер: " + game.Endpoint
                           : game.IsHostingLan ? "LAN: " + game.ActiveLanAddress
                           : "Одиночный мир";
            if (worldLine) worldLine.text = place + "  ·  " + mode;

            int day = data != null ? Mathf.FloorToInt((float)(data.clock / 1440.0)) + 1 : 1;
            if (statValues != null && statValues.Length >= 4)
            {
                if (statValues[0]) statValues[0].text = TimeSpan.FromSeconds(Time.unscaledTime).ToString(@"mm\:ss");
                if (statValues[1]) statValues[1].text = day.ToString();
                if (statValues[2]) statValues[2].text = LocalSave.Exists ? "есть" : "нет";
                if (statValues[3]) statValues[3].text = LocalSave.Exists ? "норма" : "—";
            }
        }
    }
}
