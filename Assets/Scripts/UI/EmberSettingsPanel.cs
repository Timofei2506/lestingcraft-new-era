using System;
using UnityEngine;
using UnityEngine.UI;
using LestingCraft.Presentation;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Settings body shared by the main menu and the pause menu: a tab strip, rows of
    /// real controls bound to <see cref="VisualSettings"/>, and a footer. One instance
    /// is reparented between the two hosts, so both screens always agree.
    /// </summary>
    public sealed class EmberSettingsPanel
    {
        readonly PrototypeGame game;

        GameObject root;
        RectTransform rowHost;
        EmberTabs tabs;
        string tab = "Графика";

        Text presetValue, viewValue, fogValue, fovValue, sensValue, sfxValue, ambientValue;
        UiBar viewBar, fogBar, fovBar, sensBar, sfxBar, ambientBar;
        UiSwitch postSwitch, aoSwitch;

        static readonly string[] TabKeys = { "Графика", "Звук", "Управление", "Сеть" };

        public EmberSettingsPanel(PrototypeGame game) { this.game = game; }

        public GameObject Root { get { return root; } }

        public void Build(Transform host)
        {
            root = EmberUI.Rect(host, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            root.name = "EmberSettings";
            tabs = new EmberTabs(root.transform, TabKeys, tab, key => { tab = key; RebuildRows(); },
                                 new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -44), new Vector2(452, 0));

            var scrollHost = EmberUI.Rect(root.transform, Vector2.zero, Vector2.one, new Vector2(0, 64), new Vector2(0, -56));
            RectTransform content;
            EmberUI.ScrollList(scrollHost, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, out content, 8f);
            rowHost = content;

            var foot = EmberUI.Rect(root.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 56));
            EmberUI.Label(foot, "Настройки сохраняются локально и не перезапускают мир.", EmberTheme.BodyFont, 16,
                          EmberTheme.TextMute, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(1, 1), new Vector2(2, 0), new Vector2(-330, 0));
            EmberUI.Ghost(foot, "Сбросить", ResetSettings, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-320, -18), new Vector2(-190, 18), 18);
            EmberUI.Primary(foot, "Применить", () => { if (VisualSettings.Current != null) VisualSettings.Current.Save(); Refresh(); },
                            new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-180, -19), new Vector2(0, 19), 18, "chevron");

            RebuildRows();
            Refresh();
        }

        public void Reparent(Transform host)
        {
            if (!root) return;
            root.transform.SetParent(host, false);
            EmberUI.Stretch(root.GetComponent<RectTransform>());
        }

        public void Show(bool visible)
        {
            if (root) root.SetActive(visible);
            if (visible) Refresh();
        }

        public void SelectTab(string key)
        {
            tab = key;
            if (tabs != null) tabs.Set(key);
            RebuildRows();
            Refresh();
        }

        void ClearRows()
        {
            if (!rowHost) return;
            for (int i = rowHost.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(rowHost.GetChild(i).gameObject);
        }

        RectTransform Row(int index, float height = 54f)
        {
            var go = new GameObject("Row" + index, typeof(RectTransform));
            go.transform.SetParent(rowHost, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(.5f, 1);
            rt.offsetMin = new Vector2(0, -height); rt.offsetMax = Vector2.zero;
            EmberUI.Layout(go, height);
            var bg = go.AddComponent<Image>();
            bg.sprite = EmberTheme.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = index % 2 == 0 ? EmberTheme.Card : new Color(0, 0, 0, 0);
            bg.raycastTarget = false;
            return rt;
        }

        void RowTitle(RectTransform row, string title, string hint)
        {
            EmberUI.Label(row, title, EmberTheme.BodyFont, 19, EmberTheme.Text, TextAnchor.LowerLeft,
                          new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(18, hint.Length > 0 ? 0 : -11), new Vector2(560, hint.Length > 0 ? 26 : 11)).fontStyle = FontStyle.Bold;
            if (hint.Length > 0)
                EmberUI.Label(row, hint, EmberTheme.BodyFont, 15, EmberTheme.TextMute, TextAnchor.UpperLeft,
                              new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(18, -24), new Vector2(560, 0));
        }

        UiBar Slider(RectTransform row, float min, float max, float value, Action<float> changed, Color color, out Text valueLabel)
        {
            var track = EmberUI.Round(row, EmberTheme.BarBg, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-360, -3), new Vector2(-100, 3), true);
            var fill = EmberUI.Round(track.transform, color, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(0, 0));
            fill.rectTransform.anchorMin = new Vector2(0, 0);
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            var bar = track.gameObject.AddComponent<UiBar>();
            bar.Build(track.rectTransform, fill.rectTransform, min, max, value, changed);
            valueLabel = EmberUI.Label(row, "", EmberTheme.BodyFont, 18, EmberTheme.Text, TextAnchor.MiddleRight,
                                       new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-90, -12), new Vector2(-16, 12));
            valueLabel.fontStyle = FontStyle.Bold;
            return bar;
        }

        UiSwitch Toggle(RectTransform row, bool value, Action<bool> changed)
        {
            var track = EmberUI.Round(row, value ? EmberTheme.Accent : EmberTheme.Hex(0xffffff, .13f),
                                      new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-58, -13), new Vector2(-12, 13), true);
            var knob = EmberUI.Round(track.transform, Color.white, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                                     new Vector2(-10, -10), new Vector2(10, 10));
            var sw = track.gameObject.AddComponent<UiSwitch>();
            sw.Build(track, knob.rectTransform, value, changed);
            return sw;
        }

        void RebuildRows()
        {
            ClearRows();
            int index = 0;
            if (tab == "Графика")
            {
                var r0 = Row(index++);
                RowTitle(r0, "Пресет графики", "Мобильный · Баланс · Высокий · Ультра · Кинематографичный");
                presetValue = EmberUI.Label(r0, "", EmberTheme.BodyFont, 18, EmberTheme.TextDim, TextAnchor.MiddleRight,
                                            new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-330, -22), new Vector2(-150, 22));
                EmberUI.Ghost(r0, "Сменить", CyclePreset, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-134, -19), new Vector2(-16, 19), 18);

                var r1 = Row(index++);
                RowTitle(r1, "Дальность прорисовки", "Радиус чанков вокруг игрока");
                viewBar = Slider(r1, VisualQualityPolicy.MinViewDistance, VisualQualityPolicy.MaxViewDistance(VisualSettings.IsMobile),
                                 VisualSettings.Current != null ? VisualSettings.Current.ViewDistance : 3, v =>
                                 {
                                     int rounded = Mathf.RoundToInt(v);
                                     if (VisualSettings.Current != null) { VisualSettings.Current.ViewDistance = rounded; VisualSettings.Current.Save(); }
                                     if (viewValue) viewValue.text = rounded + " чанк.";
                                 }, EmberTheme.Accent, out viewValue);

                var r2 = Row(index++);
                RowTitle(r2, "Объёмный туман", "Плотность атмосферной дымки");
                fogBar = Slider(r2, 0, 2, VisualSettings.Current != null ? VisualSettings.Current.VolumetricQuality : 1, v =>
                                {
                                    int rounded = Mathf.RoundToInt(v);
                                    if (VisualSettings.Current != null) { VisualSettings.Current.VolumetricQuality = rounded; VisualSettings.Current.Save(); }
                                    if (fogValue) fogValue.text = rounded == 0 ? "низкий" : rounded == 1 ? "средний" : "высокий";
                                }, EmberTheme.Accent, out fogValue);

                var r3 = Row(index++);
                RowTitle(r3, "Постобработка", "Bloom, виньетка, ACES-тонмаппинг");
                postSwitch = Toggle(r3, VisualSettings.Current != null && VisualSettings.Current.PostEffects, v =>
                {
                    if (VisualSettings.Current != null) { VisualSettings.Current.PostEffects = v; VisualSettings.Current.Save(); }
                });

                var r4 = Row(index++);
                RowTitle(r4, "Объёмное освещение", "Экратное затенение (SSAO)");
                aoSwitch = Toggle(r4, VisualSettings.Current != null && VisualSettings.Current.AmbientOcclusion, v =>
                {
                    if (VisualSettings.Current != null) { VisualSettings.Current.AmbientOcclusion = v; VisualSettings.Current.Save(); }
                });
            }
            else if (tab == "Звук")
            {
                var r0 = Row(index++);
                RowTitle(r0, "Громкость эффектов", "Шаги, добыча, удары");
                sfxBar = Slider(r0, 0, 1, VisualSettings.Current != null ? VisualSettings.Current.SfxVolume : .8f, v =>
                {
                    if (VisualSettings.Current != null) { VisualSettings.Current.SfxVolume = v; VisualSettings.Current.Save(); }
                    if (sfxValue) sfxValue.text = Mathf.RoundToInt(v * 100) + "%";
                }, EmberTheme.Accent, out sfxValue);

                var r1 = Row(index++);
                RowTitle(r1, "Громкость среды", "Ветер, дождь, лес");
                ambientBar = Slider(r1, 0, 1, VisualSettings.Current != null ? VisualSettings.Current.AmbientVolume : .65f, v =>
                {
                    if (VisualSettings.Current != null) { VisualSettings.Current.AmbientVolume = v; VisualSettings.Current.Save(); }
                    if (ambientValue) ambientValue.text = Mathf.RoundToInt(v * 100) + "%";
                }, EmberTheme.Accent, out ambientValue);
            }
            else if (tab == "Управление")
            {
                var r0 = Row(index++);
                RowTitle(r0, "Поле зрения", "Угол обзора камеры");
                fovBar = Slider(r0, 60, 100, VisualSettings.Current != null ? VisualSettings.Current.FieldOfView : 75f, v =>
                {
                    if (VisualSettings.Current != null) { VisualSettings.Current.FieldOfView = Mathf.RoundToInt(v); VisualSettings.Current.Save(); }
                    if (fovValue) fovValue.text = Mathf.RoundToInt(v) + "°";
                }, EmberTheme.Accent, out fovValue);

                var r1 = Row(index++);
                RowTitle(r1, "Чувствительность мыши", "0.04 — плавно, 0.25 — резко");
                sensBar = Slider(r1, .04f, .25f, VisualSettings.Current != null ? VisualSettings.Current.Sensitivity : .10f, v =>
                {
                    if (VisualSettings.Current != null) { VisualSettings.Current.Sensitivity = v; VisualSettings.Current.Save(); }
                    if (sensValue) sensValue.text = v.ToString("0.00");
                }, EmberTheme.Accent, out sensValue);

                var r2 = Row(index++);
                RowTitle(r2, "Клавиши", "ESC — пауза · E — инвентарь · 1…9 — слот · F1 — HUD · F2 — скриншот");
            }
            else
            {
                var r0 = Row(index++);
                RowTitle(r0, "Режим игры", game != null && game.Online ? "Подключён к серверу" : "Одиночный мир");
                EmberUI.Label(r0, game != null && game.Online ? game.Endpoint : "локальный хост", EmberTheme.BodyFont, 17,
                              EmberTheme.TextDim, TextAnchor.MiddleRight, new Vector2(1, .5f), new Vector2(1, .5f),
                              new Vector2(-320, -12), new Vector2(-16, 12));

                var r1 = Row(index++);
                RowTitle(r1, "LAN-адрес", "Для игроков в той же сети");
                EmberUI.Label(r1, game != null ? game.ActiveLanAddress : "—", EmberTheme.BodyFont, 17, EmberTheme.TextDim,
                              TextAnchor.MiddleRight, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-320, -12), new Vector2(-16, 12));

                var r2 = Row(index++);
                RowTitle(r2, "Порт по умолчанию", "Сервер комнат и хостинг");
                EmberUI.Label(r2, "8787", EmberTheme.BodyFont, 17, EmberTheme.TextDim, TextAnchor.MiddleRight,
                              new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-320, -12), new Vector2(-16, 12));
            }
        }

        void CyclePreset()
        {
            if (VisualSettings.Current == null) return;
            int max = VisualSettings.IsMobile ? VisualQualityPolicy.Ultra : VisualQualityPolicy.Extreme;
            int next = VisualSettings.Current.Preset + 1;
            if (next > max) next = VisualQualityPolicy.Mobile;
            VisualSettings.Current.ApplyPreset(next);
            Refresh();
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
            Refresh();
        }

        public void Refresh()
        {
            if (VisualSettings.Current == null) return;
            string[] names = { "Мобильный", "Баланс", "Высокий", "Ультра", "Кинематографичный", "Frontier", "Экстремум" };
            int p = VisualSettings.Current.Preset;
            if (presetValue) presetValue.text = p >= 0 && p < names.Length ? names[p] : p.ToString();
            if (viewBar) viewBar.Set(VisualSettings.Current.ViewDistance, false);
            if (viewValue) viewValue.text = VisualSettings.Current.ViewDistance + " чанк.";
            if (fogBar) fogBar.Set(VisualSettings.Current.VolumetricQuality, false);
            if (fogValue) fogValue.text = VisualSettings.Current.VolumetricQuality == 0 ? "низкий" : VisualSettings.Current.VolumetricQuality == 1 ? "средний" : "высокий";
            if (fovBar) fovBar.Set(VisualSettings.Current.FieldOfView, false);
            if (fovValue) fovValue.text = Mathf.RoundToInt(VisualSettings.Current.FieldOfView) + "°";
            if (sensBar) sensBar.Set(VisualSettings.Current.Sensitivity, false);
            if (sensValue) sensValue.text = VisualSettings.Current.Sensitivity.ToString("0.00");
            if (sfxBar) sfxBar.Set(VisualSettings.Current.SfxVolume, false);
            if (sfxValue) sfxValue.text = Mathf.RoundToInt(VisualSettings.Current.SfxVolume * 100) + "%";
            if (ambientBar) ambientBar.Set(VisualSettings.Current.AmbientVolume, false);
            if (ambientValue) ambientValue.text = Mathf.RoundToInt(VisualSettings.Current.AmbientVolume * 100) + "%";
            if (postSwitch) postSwitch.Set(VisualSettings.Current.PostEffects, false);
            if (aoSwitch) aoSwitch.Set(VisualSettings.Current.AmbientOcclusion, false);
        }
    }
}
