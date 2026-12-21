using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LestingCraft.Gameplay;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// In-world interface, built in code to match the reference frame: a quiet
    /// bottom-centre hotbar, centre crosshair, slim vitals and item-name/notice
    /// toasts. E (or Esc) opens the bag with the 3x3 crafting grid; while it is
    /// open the player controller is parked (Active=false) and clicks go through
    /// the shared InventoryInteraction rules, so the screen, the smoke probe and
    /// the headless checks all exercise the same inventory. Icons are the baked
    /// Generated/Icons set (Items.CatalogIds); anything missing falls back to a
    /// deterministic tint swatch instead of an invisible slot.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        static readonly Color SlotBg = new Color(.04f, .05f, .07f, .55f);
        static readonly Color SlotBorder = new Color(.75f, .78f, .82f, .35f);
        static readonly Color SlotBorderSel = new Color(.97f, .98f, 1f, .95f);
        static readonly Color PanelBg = new Color(.05f, .06f, .08f, .88f);
        static readonly Color PanelBorder = new Color(.70f, .74f, .80f, .50f);

        sealed class SlotView
        {
            public int Index; // 0..44 bag, 45..53 craft grid, -1 craft output
            public Image Border, Icon, DurFill;
            public Text Count;
            public GameObject DurRoot;
            public Image Root;
            public float Inner;
        }

        PrototypeGame game;
        SurvivalSession session;
        Font font;
        GameObject root, crosshair, panel;
        readonly List<SlotView> hotbar = new List<SlotView>();
        readonly List<SlotView> bag = new List<SlotView>();
        SlotView craftOutput;
        SlotView cursorView;
        Text nameToast, noticeText;
        Image healthFill, hungerFill;
        GameObject vitalsRoot;
        float toastT, noticeT;
        string lastNotice = "";
        int lastSelected = -1, lastRevision = -1, lastActiveItem = -1;
        readonly Dictionary<int, Sprite> icons = new Dictionary<int, Sprite>();
        Sprite placeholder;

        public bool Open { get; private set; }

        public void Attach(PrototypeGame owner, SurvivalSession session)
        {
            game = owner; this.session = session;
            font = Resources.Load<Font>("UI/Manrope") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            var canvasObject = new GameObject("HudCanvas");
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObject.AddComponent<GraphicRaycaster>();
            root = canvasObject;

            // Crosshair: two hairlines, no circle - it must never cover the target block.
            crosshair = new GameObject("Crosshair");
            crosshair.transform.SetParent(root.transform, false);
            AddBar(crosshair.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(20, 2), new Color(1, 1, 1, .55f));
            AddBar(crosshair.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(2, 20), new Color(1, 1, 1, .55f));

            // Hotbar: nine slots bottom-centre, selected slot framed bright like the concept.
            float slot = 62f, step = 68f;
            for (int i = 0; i < Inventory.HotbarCount; i++)
            {
                var view = MakeSlot(root.transform, slot, i, out var rt);
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 0f);
                rt.pivot = new Vector2(.5f, .5f);
                rt.anchoredPosition = new Vector2((i - 4) * step, 14 + slot * .5f);
                hotbar.Add(view);
            }

            // Vitals: two hairline bars resting just above the hotbar ends.
            vitalsRoot = new GameObject("Vitals");
            vitalsRoot.transform.SetParent(root.transform, false);
            healthFill = MakeBar(vitalsRoot.transform, left: true, new Color(.82f, .22f, .16f));
            hungerFill = MakeBar(vitalsRoot.transform, left: false, new Color(.85f, .58f, .22f));

            nameToast = MakeText(root.transform, "", 25, new Color(.97f, .98f, 1f));
            Place(nameToast.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 112), new Vector2(700, 34));
            noticeText = MakeText(root.transform, "", 22, new Color(.98f, .92f, .80f));
            Place(noticeText.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 146), new Vector2(900, 32));
            noticeText.color = new Color(.98f, .92f, .80f, 0);
            nameToast.color = new Color(.97f, .98f, 1f, 0);

            BuildInventoryPanel();
            panel.SetActive(false);
        }

        void BuildInventoryPanel()
        {
            panel = new GameObject("InventoryPanel");
            panel.transform.SetParent(root.transform, false);
            var prt = panel.AddComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = new Vector2(.5f, .5f);
            prt.pivot = new Vector2(.5f, .5f);
            prt.sizeDelta = new Vector2(828, 566);
            var border = panel.AddComponent<Image>();
            border.color = PanelBorder;
            var bgObject = new GameObject("Bg");
            bgObject.transform.SetParent(panel.transform, false);
            var bgRt = bgObject.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(3, 3); bgRt.offsetMax = new Vector2(-3, -3);
            bgObject.AddComponent<Image>().color = PanelBg;

            var title = MakeText(panel.transform, "Инвентарь", 27, new Color(.94f, .96f, .99f));
            Place(title.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -16), new Vector2(300, 38));
            title.alignment = TextAnchor.MiddleLeft;

            // Storage: slots 9..44 in four rows of nine (54px cells, 6px gaps).
            for (int slot = 9; slot < Inventory.SlotCount; slot++)
            {
                int i = slot - 9, col = i % 9, row = i / 9;
                var view = MakeSlot(panel.transform, 54, slot, out var rt);
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(20 + col * 60, -64 - row * 60);
                bag.Add(view);
            }
            // Hotbar row inside the panel mirrors the HUD row selection.
            for (int slot = 0; slot < Inventory.HotbarCount; slot++)
            {
                var view = MakeSlot(panel.transform, 54, slot, out var rt);
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(20 + slot * 60, -64 - 4 * 60 - 8);
                bag.Add(view);
            }

            // Crafting 3x3 with its own output cell; Take() semantics live in CraftingTable.
            var craftTitle = MakeText(panel.transform, "Создание 3×3", 19, new Color(.72f, .79f, .88f));
            Place(craftTitle.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 1), new Vector2(596, -64), new Vector2(210, 28));
            craftTitle.alignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < 9; i++)
            {
                int col = i % 3, row = i / 3;
                var view = MakeSlot(panel.transform, 46, 45 + i, out var rt);
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(596 + col * 51, -100 - row * 51);
                bag.Add(view);
            }
            var arrow = MakeText(panel.transform, "→", 34, new Color(.85f, .88f, .92f));
            Place(arrow.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 1), new Vector2(752, -150), new Vector2(36, 40));
            craftOutput = MakeSlot(panel.transform, 62, -1, out var ort);
            ort.anchorMin = ort.anchorMax = Vector2.zero;
            ort.pivot = new Vector2(0, 1);
            ort.anchoredPosition = new Vector2(790 - 62, -158);

            var hint = MakeText(panel.transform, "E / Esc — закрыть · ЛКМ/ПКМ — взять/положить · Shift+ЛКМ — быстро переложить/создать всё", 16, new Color(.62f, .68f, .76f));
            Place(hint.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -528), new Vector2(760, 26));
            hint.alignment = TextAnchor.MiddleLeft;

            // Cursor-held stack follows the mouse while the panel is open.
            cursorView = MakeSlot(root.transform, 54, -2, out var crt);
            crt.anchorMin = crt.anchorMax = new Vector2(.5f, .5f);
            crt.pivot = new Vector2(.5f, .5f);
            cursorView.Root.gameObject.SetActive(false);
        }

        SlotView MakeSlot(Transform parent, float size, int index, out RectTransform rt)
        {
            var go = new GameObject("Slot" + index);
            go.transform.SetParent(parent, false);
            rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size + 4, size + 4);
            var view = new SlotView { Index = index, Inner = size - 14 };
            view.Root = go.AddComponent<Image>();
            view.Border = view.Root; view.Border.color = SlotBorder;

            var bg = new GameObject("Bg");
            bg.transform.SetParent(go.transform, false);
            var bgrt = bg.AddComponent<RectTransform>();
            bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = new Vector2(2, 2); bgrt.offsetMax = new Vector2(-2, -2);
            bg.AddComponent<Image>().color = SlotBg;

            var iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(go.transform, false);
            var irt = iconObject.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(6, 6); irt.offsetMax = new Vector2(-6, -6);
            view.Icon = iconObject.AddComponent<Image>();
            view.Icon.preserveAspect = true;
            view.Icon.raycastTarget = false;

            var countObject = new GameObject("Count");
            countObject.transform.SetParent(go.transform, false);
            var crt = countObject.AddComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(1, 0);
            crt.pivot = new Vector2(1, 0);
            crt.anchoredPosition = new Vector2(-3, 1);
            crt.sizeDelta = new Vector2(40, 24);
            view.Count = countObject.AddComponent<Text>();
            view.Count.font = font; view.Count.fontSize = 20;
            view.Count.color = Color.white; view.Count.alignment = TextAnchor.LowerRight;
            view.Count.raycastTarget = false;
            var shadow = countObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .65f); shadow.effectDistance = new Vector2(1.5f, -1.5f);

            var durObject = new GameObject("Durability");
            durObject.transform.SetParent(go.transform, false);
            var drt = durObject.AddComponent<RectTransform>();
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
            drt.offsetMin = new Vector2(7, 4); drt.offsetMax = new Vector2(-7, -4);
            durObject.AddComponent<Image>().color = new Color(0, 0, 0, .45f);
            var fillObject = new GameObject("Fill");
            fillObject.transform.SetParent(durObject.transform, false);
            var frt = fillObject.AddComponent<RectTransform>();
            frt.anchorMin = new Vector2(0, .5f); frt.anchorMax = new Vector2(0, .5f);
            frt.pivot = new Vector2(0, .5f); frt.sizeDelta = new Vector2(100, 3);
            frt.anchoredPosition = Vector2.zero;
            view.DurFill = fillObject.AddComponent<Image>();
            view.DurFill.color = new Color(.55f, .85f, .45f);
            view.DurRoot = durObject; view.DurRoot.SetActive(false);

            if (index >= -1)
            {
                var trigger = go.AddComponent<EventTrigger>();
                var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                entry.callback.AddListener(data => OnSlotClicked(index, (PointerEventData)data));
                trigger.triggers.Add(entry);
            }
            return view;
        }

        Image MakeBar(Transform parent, bool left, Color color)
        {
            var backing = AddBar(parent, new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(left ? -312 : 312, 92), new Vector2(300, 6), new Color(0, 0, 0, .40f));
            var fillObject = new GameObject("Fill");
            fillObject.transform.SetParent(backing.transform, false);
            var frt = fillObject.AddComponent<RectTransform>();
            frt.anchorMin = new Vector2(left ? 0 : 1, .5f); frt.anchorMax = new Vector2(left ? 0 : 1, .5f);
            frt.pivot = new Vector2(left ? 0 : 1, .5f);
            frt.anchoredPosition = Vector2.zero;
            frt.sizeDelta = new Vector2(300, 6);
            var fill = fillObject.AddComponent<Image>();
            fill.color = color;
            return fill;
        }

        static Image AddBar(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        Text MakeText(Transform parent, string text, int size, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .55f); shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        static void Place(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        // ------------------------------------------------------------------ open/close

        public void SetOpen(bool open)
        {
            if (Open == open || session == null) return;
            Open = open;
            panel.SetActive(open);
            crosshair.SetActive(!open);
            cursorView.Root.gameObject.SetActive(open);
            if (game) game.OnHudInventoryChanged(open);
            if (!open)
            {
                var inv = session.Inventory;
                CraftingTable.ReturnGrid(inv);
                if (inv.cursor.count > 0 && inv.AddStack(inv.cursor.Clone())) inv.cursor = new ItemStack();
                session.Checkpoint();
            }
            lastRevision = -1; // force a full refresh on the next frame
        }

        void OnSlotClicked(int index, PointerEventData data)
        {
            if (session == null || !Open) return;
            var inv = session.Inventory;
            bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            if (index == -1)
            {
                CraftingTable.Take(inv, 3, shift);
                lastRevision = -1;
                return;
            }
            InventoryInteraction.Click(inv, index, data.button == PointerEventData.InputButton.Right, shift);
            lastRevision = -1;
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            if (game == null || session == null) return;
            bool inWorld = game.InWorld;
            if (root.activeSelf != inWorld) root.SetActive(inWorld);
            if (!inWorld) return;

            var keyboard = Keyboard.current;
            if (keyboard != null && !game.Paused)
            {
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    if (Open) SetOpen(false); else if (!session.Vitals.dead) SetOpen(true);
                }
                else if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    if (Open) SetOpen(false); else game.TogglePause();
                }
            }

            var inv = session.Inventory;
            RefreshHotbar(inv);
            RefreshToasts(inv);
            if (Open) { RefreshBag(inv); FollowCursor(inv); }
            else if (cursorView.Root.gameObject.activeSelf) cursorView.Root.gameObject.SetActive(false);

            vitalsRoot.SetActive(!session.Creative);
            if (!session.Creative)
            {
                healthFill.rectTransform.sizeDelta = new Vector2(300 * Mathf.Clamp01(session.Vitals.health / 100f), 6);
                hungerFill.rectTransform.sizeDelta = new Vector2(300 * Mathf.Clamp01(session.Vitals.hunger / 100f), 6);
            }
        }

        void RefreshHotbar(Inventory inv)
        {
            int revision = inv.revision, selected = inv.selected;
            int activeItem = inv.Active.count > 0 ? inv.Active.item : 0;
            if (revision == lastRevision && selected == lastSelected && activeItem == lastActiveItem) return;
            bool selectionChanged = selected != lastSelected || activeItem != lastActiveItem;
            lastRevision = revision; lastSelected = selected; lastActiveItem = activeItem;
            for (int i = 0; i < hotbar.Count; i++)
            {
                Render(hotbar[i], inv.slots[i]);
                hotbar[i].Border.color = i == selected ? SlotBorderSel : SlotBorder;
                hotbar[i].Root.rectTransform.localScale = i == selected ? Vector3.one * 1.07f : Vector3.one;
            }
            if (selectionChanged && activeItem > 0)
            {
                nameToast.text = Items.Get(activeItem).Name;
                toastT = 1.6f;
            }
            if (Open) lastRevision = -1; // bag refresh below keeps the panel honest every frame
        }

        void RefreshToasts(Inventory inv)
        {
            float dt = Time.deltaTime;
            if (toastT > 0) toastT -= dt;
            var toastColor = nameToast.color;
            toastColor.a = Mathf.Clamp01(toastT * 1.6f);
            nameToast.color = toastColor;

            string notice = session.Notice ?? "";
            if (notice != lastNotice) { lastNotice = notice; if (notice.Length > 0) noticeT = 3.4f; }
            if (noticeT > 0) noticeT -= dt;
            noticeText.text = notice;
            var noticeColor = noticeText.color;
            noticeColor.a = Mathf.Clamp01(noticeT) * (notice.Length > 0 ? 1f : 0f);
            noticeText.color = noticeColor;
        }

        void RefreshBag(Inventory inv)
        {
            foreach (var view in bag)
            {
                if (view.Index == -1) continue;
                Render(view, InventoryInteraction.Get(inv, view.Index));
                if (view.Index < Inventory.HotbarCount)
                {
                    bool selected = view.Index == inv.selected;
                    view.Border.color = selected ? SlotBorderSel : SlotBorder;
                }
            }
            var recipe = CraftingTable.Match(inv.grid, 3);
            Render(craftOutput, recipe == null ? null : new ItemStack { item = recipe.Output, count = recipe.Count, durability = Items.Get(recipe.Output).Durability });
            craftOutput.Border.color = recipe != null ? SlotBorderSel : SlotBorder;
        }

        void FollowCursor(Inventory inv)
        {
            Render(cursorView, inv.cursor);
            var rt = cursorView.Root.rectTransform;
            var mouse = Mouse.current;
            if (mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(rt.parent as RectTransform, mouse.position.ReadValue(), null, out var local))
                rt.anchoredPosition = local;
        }

        void Render(SlotView view, ItemStack stack)
        {
            bool empty = stack == null || stack.count <= 0 || stack.item == 0;
            if (empty)
            {
                view.Icon.enabled = false;
                view.Count.enabled = false;
                view.DurRoot.SetActive(false);
                return;
            }
            var sprite = IconFor(stack.item);
            view.Icon.enabled = true;
            view.Icon.sprite = sprite ?? Placeholder();
            view.Icon.color = sprite != null ? Color.white : TintFor(stack.item);
            view.Count.enabled = stack.count > 1;
            if (stack.count > 1) view.Count.text = stack.count.ToString();
            int maxDur = Items.Get(stack.item).Durability;
            bool showDur = maxDur > 0 && stack.durability < maxDur && stack.durability > 0;
            view.DurRoot.SetActive(showDur);
            if (showDur)
            {
                float frac = Mathf.Clamp01((float)stack.durability / maxDur);
                view.DurFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, (view.Inner - 2) * frac), 3);
                view.DurFill.color = frac > .5f ? new Color(.55f, .85f, .45f) : frac > .25f ? new Color(.9f, .75f, .3f) : new Color(.9f, .35f, .25f);
            }
        }

        Sprite IconFor(int item)
        {
            if (icons.TryGetValue(item, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>("Generated/Icons/Item" + item);
            var sprite = tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f)) : null;
            icons[item] = sprite;
            return sprite;
        }

        Sprite Placeholder()
        {
            if (placeholder) return placeholder;
            var tex = new Texture2D(2, 2);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            placeholder = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(.5f, .5f));
            return placeholder;
        }

        static Color TintFor(int item)
        {
            uint h = (uint)(item * 2654435761u);
            return new Color(.45f + (h & 255) / 510f, .45f + ((h >> 8) & 255) / 510f, .5f + ((h >> 16) & 255) / 510f);
        }
    }
}
