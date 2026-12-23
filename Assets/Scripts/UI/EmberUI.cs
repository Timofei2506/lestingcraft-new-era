using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LestingCraft.Runtime
{
    public enum EmberButtonKind { Primary, Ghost, Quiet, Danger, Bare }

    /// <summary>
    /// Construction helpers shared by every Ember screen. Nothing is serialised:
    /// the whole interface is built in code on top of uGUI, exactly like the old
    /// GameInterface did, so the Main scene stays clean and diffs stay readable.
    /// </summary>
    public static class EmberUI
    {
        public static RectTransform Rect(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject("Rect", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = oMin; rt.offsetMax = oMax;
            rt.pivot = new Vector2(.5f, .5f);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public static RectTransform Top(Transform parent, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(.5f, 1);
            rt.offsetMin = new Vector2(0, -height); rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Flat(Transform parent, Color color, bool raycast = false)
        {
            var rt = Rect(parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = raycast;
            return img;
        }

        public static Image Flat(Transform parent, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool raycast = false)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Rounded (18 px) sliced image: the base surface of every card and pill.</summary>
        public static Image Round(Transform parent, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool raycast = false)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = EmberTheme.Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = color; img.raycastTarget = raycast;
            return img;
        }

        public static Image Round(Transform parent, Color color, bool raycast = false)
        {
            return Round(parent, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, raycast);
        }

        public static Text Label(Transform parent, string text, Font font, int size, Color color, TextAnchor anchor,
                                 Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool raycast = false)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = raycast;
            t.supportRichText = false;
            return t;
        }

        public static Text Label(Transform parent, string text, Font font, int size, Color color, TextAnchor anchor, bool raycast = false)
        {
            return Label(parent, text, font, size, color, anchor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, raycast);
        }

        public static Text Body(Transform parent, string text, int size, Color color, TextAnchor anchor, bool raycast = false)
        {
            return Label(parent, text, EmberTheme.BodyFont, size, color, anchor, raycast);
        }

        public static Text Title(Transform parent, string text, int size, Color color, TextAnchor anchor)
        {
            var t = Label(parent, text, EmberTheme.TitleFont, size, color, anchor);
            return t;
        }

        /// <summary>Sliced icon image from EmberIcons; tinted, non-interactive by default.</summary>
        public static RawImage Icon(Transform parent, string icon, Color tint,
                                    Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = EmberIcons.Get(icon);
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        public static RawImage Icon(Transform parent, string icon, Color tint, float size)
        {
            return Icon(parent, icon, tint, new Vector2(0, .5f), new Vector2(0, .5f),
                        new Vector2(0, -size * .5f), new Vector2(size, size * .5f));
        }

        public static void Item(Transform parent, Texture2D texture, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = texture;
            img.raycastTarget = false;
        }

        /// <summary>Primary / ghost / quiet / danger button. Returns the Button for wiring.</summary>
        public static Button Button(Transform parent, string text, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
                                    Action onClick, EmberButtonKind kind = EmberButtonKind.Ghost, int fontSize = 22, string icon = null)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var go = rt.gameObject;
            go.name = "Btn_" + (text ?? kind.ToString());

            Color fill;
            switch (kind)
            {
                case EmberButtonKind.Primary: fill = EmberTheme.Accent; break;
                case EmberButtonKind.Danger: fill = EmberTheme.WithAlpha(EmberTheme.Danger, .18f); break;
                case EmberButtonKind.Bare: fill = new Color(0, 0, 0, 0); break;
                case EmberButtonKind.Quiet: fill = EmberTheme.Hex(0xffffff, .02f); break;
                default: fill = EmberTheme.CardHot; break;
            }

            var bg = go.AddComponent<Image>();
            bg.sprite = EmberTheme.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = fill;
            bg.raycastTarget = true;
            Graphic tintTarget = bg;

            if (kind == EmberButtonKind.Primary)
            {
                var glow = Round(go.transform, EmberTheme.WithAlpha(EmberTheme.Accent, .22f),
                                 new Vector2(0, 0), new Vector2(1, 1), new Vector2(-3, -6), new Vector2(3, 2));
                glow.raycastTarget = false;
            }
            if (kind == EmberButtonKind.Ghost || kind == EmberButtonKind.Danger)
            {
                var border = Round(go.transform, EmberTheme.Line, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 0));
                border.raycastTarget = false;
                var inner = Round(go.transform, fill, new Vector2(0, 0), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-1, -1));
                inner.raycastTarget = false;
                bg.color = new Color(0, 0, 0, 0);
                tintTarget = inner;
            }

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = tintTarget;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = kind == EmberButtonKind.Primary ? new Color(1.08f, 1.08f, 1.08f, 1f) : new Color(1.25f, 1.25f, 1.25f, 1f);
            cb.pressedColor = new Color(.82f, .82f, .82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(.55f, .55f, .55f, .8f);
            cb.fadeDuration = .08f;
            btn.colors = cb;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            float textLeft = 0f;
            if (!string.IsNullOrEmpty(icon))
            {
                Icon(go.transform, icon, kind == EmberButtonKind.Primary ? Color.white : EmberTheme.Text,
                     new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(18, -9), new Vector2(36, 9));
                textLeft = 26f;
            }

            var label = Label(go.transform, text ?? "", EmberTheme.BodyFont, fontSize,
                              kind == EmberButtonKind.Primary ? Color.white : EmberTheme.Text,
                              TextAnchor.MiddleCenter, true);
            if (textLeft > 0f)
            {
                label.rectTransform.offsetMin = new Vector2(textLeft, 0);
            }
            var bold = label;
            bold.fontStyle = FontStyle.Bold;

            var click = go.AddComponent<EmberButtonPress>();
            click.button = btn;
            return btn;
        }

        public static Button Primary(Transform parent, string text, Action onClick, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, int fontSize = 22, string icon = null)
        {
            return Button(parent, text, aMin, aMax, oMin, oMax, onClick, EmberButtonKind.Primary, fontSize, icon);
        }

        public static Button Ghost(Transform parent, string text, Action onClick, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, int fontSize = 20, string icon = null)
        {
            return Button(parent, text, aMin, aMax, oMin, oMax, onClick, EmberButtonKind.Ghost, fontSize, icon);
        }

        /// <summary>Square icon-only button (window controls, row actions).</summary>
        public static Button IconButton(Transform parent, string icon, Action onClick, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color? tint = null)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var go = rt.gameObject;
            go.name = "IconBtn_" + icon;
            var bg = go.AddComponent<Image>();
            bg.sprite = EmberTheme.Rounded; bg.type = Image.Type.Sliced;
            bg.color = EmberTheme.Card;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.4f, 1.4f, 1.4f, 1f);
            cb.pressedColor = new Color(.85f, .85f, .85f, 1f);
            cb.fadeDuration = .08f;
            btn.colors = cb;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var img = Icon(go.transform, icon, tint ?? EmberTheme.Text,
                           new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-8, -8), new Vector2(8, 8));
            img.raycastTarget = false;
            return btn;
        }

        /// <summary>Vertical scroll view: card background, masked viewport, layouted content.</summary>
        public static GameObject ScrollList(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
                                            out RectTransform content, float spacing = 10f, int pad = 0)
        {
            var panel = Rect(parent, aMin, aMax, oMin, oMax).gameObject;
            panel.name = "Scroll";
            var viewportGo = new GameObject("Viewport", typeof(RectTransform));
            viewportGo.transform.SetParent(panel.transform, false);
            var viewport = viewportGo.GetComponent<RectTransform>();
            Stretch(viewport);
            viewportGo.AddComponent<RectMask2D>();
            var scroll = panel.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 26f;

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewport, false);
            var rt = contentGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(.5f, 1);
            rt.offsetMin = new Vector2(0, 0);
            rt.offsetMax = new Vector2(0, 0);
            rt.sizeDelta = new Vector2(0, 0);
            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(pad, pad, pad, pad);
            contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = rt;
            content = rt;
            return panel;
        }

        public static LayoutElement Layout(GameObject go, float height, float minWidth = -1f)
        {
            var le = go.GetComponent<LayoutElement>();
            if (!le) le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            if (minWidth > 0f) le.minWidth = minWidth;
            return le;
        }

        /// <summary>Text field matching the concept's dark inset inputs.</summary>
        public static InputField Input(Transform parent, string value, string placeholder,
                                       Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(parent, aMin, aMax, oMin, oMax);
            var go = rt.gameObject;
            go.name = "Input";
            var bg = go.AddComponent<Image>();
            bg.sprite = EmberTheme.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = EmberTheme.Hex(0x000000, .35f);

            var textRect = Rect(go.transform, Vector2.zero, Vector2.one, new Vector2(14, 2), new Vector2(-14, -2));
            var text = textRect.gameObject.AddComponent<Text>();
            text.font = EmberTheme.BodyFont; text.fontSize = 18; text.color = EmberTheme.Text;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;

            var phRect = Rect(go.transform, Vector2.zero, Vector2.one, new Vector2(14, 2), new Vector2(-14, -2));
            var ph = phRect.gameObject.AddComponent<Text>();
            ph.font = EmberTheme.BodyFont; ph.fontSize = 18; ph.color = EmberTheme.TextMute;
            ph.alignment = TextAnchor.MiddleLeft;
            ph.horizontalOverflow = HorizontalWrapMode.Overflow;
            ph.verticalOverflow = VerticalWrapMode.Overflow;
            ph.fontStyle = FontStyle.Italic;
            ph.raycastTarget = false;

            var input = go.AddComponent<InputField>();
            input.textComponent = text;
            input.placeholder = ph;
            input.text = value ?? "";
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = 96;
            input.navigation = new Navigation { mode = Navigation.Mode.None };
            return input;
        }

        public static void Divider(Transform parent, float y)
        {
            Flat(parent, EmberTheme.LineSoft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 1), new Vector2(0, y));
        }
    }

    /// <summary>Hover lift for buttons: keeps the concept's 1 px rise without animator assets.</summary>
    public sealed class EmberButtonPress : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public Button button;
        RectTransform rt;
        Vector2 basePos;
        bool grabbed;

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!button || !button.interactable) return;
            if (!grabbed) { rt = (RectTransform)transform; basePos = rt.anchoredPosition; grabbed = true; }
            rt.anchoredPosition = basePos + new Vector2(0, 1f);
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e)
        {
            if (grabbed) rt.anchoredPosition = basePos;
        }
    }

    /// <summary>Slider without the stock Slider prefab: track image plus anchored fill.</summary>
    public sealed class UiBar : MonoBehaviour, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IPointerClickHandler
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
            if (fillRect) fillRect.anchorMax = new Vector2(Mathf.Clamp01(n), fillRect.anchorMax.y);
            if (notify && changed != null) changed(value);
        }

        float ValueFrom(UnityEngine.EventSystems.PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out local)) return value;
            float width = track.rect.width;
            float n = width > 1f ? Mathf.Clamp01((local.x - track.rect.xMin) / width) : 0f;
            return minValue + n * (maxValue - minValue);
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData e) { Set(ValueFrom(e)); }
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { Set(ValueFrom(e)); }
    }

    /// <summary>Two-state switch drawn as a rounded track with a sliding knob.</summary>
    public sealed class UiSwitch : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public Action<bool> changed;
        public Color onColor = EmberTheme.Accent, offColor = EmberTheme.Hex(0xffffff, .13f);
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
            if (knob) knob.anchoredPosition = new Vector2(v ? 11f : -11f, 0f);
            if (notify && changed != null) changed(v);
        }

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { Set(!on); }
    }

    /// <summary>Pill tab strip. Only one tab is highlighted at a time, exactly like the concept.</summary>
    public sealed class EmberTabs
    {
        sealed class Entry
        {
            public string key;
            public Image bg;
            public Text label;
        }

        readonly List<Entry> entries = new List<Entry>();
        public string Current { get; private set; }

        public EmberTabs(Transform parent, string[] keys, string initial, Action<string> onPick,
                         Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var bar = EmberUI.Round(parent, EmberTheme.Hex(0xffffff, .045f), aMin, aMax, oMin, oMax, true);
            bar.gameObject.name = "Tabs";
            Current = initial;

            float x = 6f;
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                float width = 26f + key.Length * 8.6f;
                var rt = EmberUI.Rect(bar.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(x, 5), new Vector2(x + width, -5));
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = EmberTheme.Rounded; bg.type = Image.Type.Sliced;
                bg.color = key == initial ? EmberTheme.Accent : new Color(0, 0, 0, 0);
                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                var cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
                cb.pressedColor = new Color(.85f, .85f, .85f, 1f);
                cb.fadeDuration = .08f;
                btn.colors = cb;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                var label = EmberUI.Label(rt, key, EmberTheme.BodyFont, 18,
                                          key == initial ? Color.white : EmberTheme.TextDim, TextAnchor.MiddleCenter, true);
                label.fontStyle = FontStyle.Bold;
                btn.onClick.AddListener(() => Pick(key, onPick));
                entries.Add(new Entry { key = key, bg = bg, label = label });
                x += width + 4f;
            }
        }

        void Pick(string key, Action<string> onPick)
        {
            Current = key;
            Refresh();
            if (onPick != null) onPick(key);
        }

        public void Set(string key)
        {
            Current = key;
            Refresh();
        }

        public void Refresh()
        {
            foreach (var e in entries)
            {
                bool active = e.key == Current;
                if (e.bg) e.bg.color = active ? EmberTheme.Accent : new Color(0, 0, 0, 0);
                if (e.label) e.label.color = active ? Color.white : EmberTheme.TextDim;
            }
        }
    }
}
