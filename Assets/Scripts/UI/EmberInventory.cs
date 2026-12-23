using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LestingCraft.Gameplay;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Minecraft-style inventory over the running world. Slots are addressed with the
    /// game's own scheme (0..44 bag, 45..53 crafting, 54..56 furnace, 58..65 worn,
    /// 66 offhand) and every click is delegated to <see cref="InventoryInteraction"/>,
    /// so the screen never re-implements stack rules.
    /// </summary>
    public sealed class EmberInventory
    {
        const int SlotSize = 56;
        const int Gap = 6;

        readonly PrototypeGame game;
        readonly List<EmberSlotView> slots = new List<EmberSlotView>();

        Canvas canvas;
        GameObject panel;
        EmberPlayerPreview preview;
        Text hoverName;
        RawImage cursorIcon;
        Text cursorCount;
        GameObject craftResultGo;
        RawImage craftResultIcon;
        Text craftResultCount;
        Image[] statFills;
        Text[] statValues;
        int lastRevision = -1;

        public bool Open { get; private set; }

        public EmberInventory(PrototypeGame game) { this.game = game; }

        Inventory Inv { get { return game != null && game.Session != null ? game.Session.Inventory : null; } }

        // --------------------------------------------------------------- building

        public void Build()
        {
            canvas = new GameObject("EmberInventory").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 320;
            canvas.overrideSorting = true;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            var root = EmberUI.Rect(canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            root.name = "InventoryRoot";
            EmberUI.Flat(root.transform, EmberTheme.Scrim, true);
            EmberUI.Rect(root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
                   .gameObject.AddComponent<EmberCloseCatcher>().onClick = () => SetOpen(false);

            panel = EmberUI.Rect(root.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                                 new Vector2(-880, -470), new Vector2(880, 470)).gameObject;
            panel.name = "InventoryPanel";
            EmberUI.Round(panel.transform, EmberTheme.Line, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).raycastTarget = false;
            EmberUI.Round(panel.transform, EmberTheme.Panel, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1), true).raycastTarget = true;

            // header
            var header = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -72), new Vector2(0, 0));
            EmberUI.Icon(header, "bag", EmberTheme.AccentHi, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(24, -12), new Vector2(48, 12));
            var title = EmberUI.Label(header, "Инвентарь", EmberTheme.TitleFont, 24, EmberTheme.Text, TextAnchor.MiddleLeft,
                                      new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(58, -16), new Vector2(320, 16));
            title.fontStyle = FontStyle.Bold;
            EmberUI.Label(header, "ЛКМ — взять · ПКМ — половину · Shift — быстро · E / ESC — закрыть",
                          EmberTheme.BodyFont, 16, EmberTheme.TextMute, TextAnchor.MiddleLeft,
                          new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(330, -12), new Vector2(900, 12));
            EmberUI.IconButton(header, "close", () => SetOpen(false),
                               new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-56, -18), new Vector2(-20, 18));
            EmberUI.Flat(panel.transform, EmberTheme.LineSoft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -73), new Vector2(0, -72));

            BuildLeftColumn();
            BuildCenterColumn();
            BuildRightColumn();

            // hovered item name (MC style, under the grid)
            hoverName = EmberUI.Label(panel.transform, "", EmberTheme.BodyFont, 20, EmberTheme.Text, TextAnchor.MiddleCenter,
                                      new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-400, 14), new Vector2(400, 46));

            // cursor stack follows the mouse
            var cursorRect = EmberUI.Rect(canvas.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(52, 52));
            cursorIcon = cursorRect.gameObject.AddComponent<RawImage>();
            cursorIcon.raycastTarget = false;
            cursorCount = EmberUI.Label(cursorRect, "", EmberTheme.BodyFont, 20, Color.white, TextAnchor.LowerRight,
                                        new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-4, 4));
            cursorCount.fontStyle = FontStyle.Bold;
            cursorRect.gameObject.SetActive(false);

            canvas.gameObject.SetActive(false);
        }

        void BuildLeftColumn()
        {
            float x = 24f, y = -96f, width = 300f;

            var equip = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 246), new Vector2(x + width, y));
            EmberUI.Round(equip, EmberTheme.Card);
            PanelTitle(equip, "users", "Экипировка");
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4, row = i / 4;
                float sx = 22 + col * (SlotSize + Gap);
                float sy = 62 + row * (SlotSize + Gap + 16);
                Slot(equip, 58 + i, sx, sy, SlotSize, true);
                var caption = EmberUI.Label(equip, Equipment.Names[i].ToUpperInvariant(), EmberTheme.BodyFont, 11, EmberTheme.TextMute, TextAnchor.UpperCenter,
                                            new Vector2(0, 1), new Vector2(0, 1), new Vector2(sx - 4, -sy - SlotSize - 15), new Vector2(sx + SlotSize + 4, -sy - SlotSize));
                caption.raycastTarget = false;
            }

            var off = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 246 - 12 - 104), new Vector2(x + width, y - 246 - 12));
            EmberUI.Round(off, EmberTheme.Card);
            PanelTitle(off, "flame", "Вторая рука");
            Slot(off, 66, 22, 52, SlotSize, true);
            EmberUI.Label(off, "Факел освещает путь,\nне занимая руку", EmberTheme.BodyFont, 13, EmberTheme.TextMute, TextAnchor.MiddleLeft,
                          new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -96), new Vector2(292, -52));

            var keys = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 246 - 12 - 104 - 12 - 196), new Vector2(x + width, y - 246 - 12 - 104 - 12));
            EmberUI.Round(keys, EmberTheme.Card);
            PanelTitle(keys, "chevron", "Управление");
            string[] lines = { "ЛКМ — взять стак", "ПКМ — половину", "Shift — быстрый перенос", "Клик по броне — надеть", "E / ESC — закрыть" };
            for (int i = 0; i < lines.Length; i++)
            {
                EmberUI.Label(keys, lines[i], EmberTheme.BodyFont, 14, i == 0 ? EmberTheme.Text : EmberTheme.TextDim, TextAnchor.MiddleLeft,
                              new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -56 - i * 26), new Vector2(-16, -34 - i * 26));
            }
        }

        void BuildCenterColumn()
        {
            float x = 344f;
            float width = 932f;

            preview = EmberPlayerPreview.Create(panel.transform, new Vector2(0, 1), new Vector2(0, 1),
                                                new Vector2(x + 296, -96 - 300), new Vector2(x + 296 + 340, -96));
            EmberUI.Label(panel.transform, "Потяните модель, чтобы повернуть", EmberTheme.BodyFont, 13, EmberTheme.TextMute,
                          TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(0, 1),
                          new Vector2(x + 296, -96 - 330), new Vector2(x + 296 + 340, -96 - 300));

            // bag: 4 rows × 9
            var bag = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -96 - 300 - 16 - 314), new Vector2(x + width, -96 - 300 - 16));
            EmberUI.Round(bag, EmberTheme.Card);
            PanelTitle(bag, "bag", "Сумка");
            for (int i = 0; i < 36; i++)
            {
                Slot(bag, 9 + i, 24 + (i % 9) * (SlotSize + Gap), 46 + (i / 9) * (SlotSize + Gap), SlotSize);
            }

            var hotbar = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1),
                                      new Vector2(x, -96 - 300 - 16 - 314 - 10 - SlotSize - 20), new Vector2(x + width, -96 - 300 - 16 - 314 - 10));
            EmberUI.Round(hotbar, EmberTheme.Card);
            for (int i = 0; i < 9; i++)
            {
                Slot(hotbar, i, 24 + i * (SlotSize + Gap), 10, SlotSize);
            }
        }

        void BuildRightColumn()
        {
            float x = 1296f, width = 440f;
            float y = -96f;

            var state = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 214), new Vector2(x + width, y));
            EmberUI.Round(state, EmberTheme.Card);
            PanelTitle(state, "shield", "Состояние");
            statFills = new Image[5];
            statValues = new Text[5];
            string[] names = { "Здоровье", "Сытость", "Броня", "Тепло", "Воздух" };
            Color[] colors =
            {
                EmberTheme.Hex(0xd8352a), EmberTheme.Hex(0xd08a12), EmberTheme.Hex(0x8b96a6),
                EmberTheme.Hex(0x3a7bd5), EmberTheme.Hex(0x6fb2ff)
            };
            for (int i = 0; i < 5; i++)
            {
                float ry = -58 - i * 30;
                EmberUI.Label(state, names[i], EmberTheme.BodyFont, 14, EmberTheme.TextDim, TextAnchor.MiddleLeft,
                              new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, ry - 12), new Vector2(130, ry + 12));
                var track = EmberUI.Round(state, EmberTheme.BarBg, new Vector2(0, 1), new Vector2(0, 1), new Vector2(130, ry - 4), new Vector2(352, ry + 4));
                var fill = EmberUI.Round(track.transform, colors[i], new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, Vector2.zero);
                fill.rectTransform.anchorMax = new Vector2(1, 1);
                statFills[i] = fill;
                statValues[i] = EmberUI.Label(state, "", EmberTheme.BodyFont, 14, EmberTheme.Text, TextAnchor.MiddleRight,
                                              new Vector2(0, 1), new Vector2(0, 1), new Vector2(356, ry - 12), new Vector2(420, ry + 12));
                statValues[i].fontStyle = FontStyle.Bold;
            }

            // crafting 3×3
            var craft = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 214 - 12 - 286), new Vector2(x + width, y - 214 - 12));
            EmberUI.Round(craft, EmberTheme.Card);
            PanelTitle(craft, "craft", "Крафт 3 × 3");
            for (int i = 0; i < 9; i++)
            {
                Slot(craft, 45 + i, 24 + (i % 3) * (SlotSize + Gap), 46 + (i / 3) * (SlotSize + Gap), SlotSize);
            }
            EmberUI.Icon(craft, "arrow", EmberTheme.TextMute, new Vector2(0, 1), new Vector2(0, 1),
                         new Vector2(226, -46 - SlotSize - 6), new Vector2(250, -46 - 6));

            var result = EmberUI.Rect(craft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(268, -46 - 68), new Vector2(268 + 68, -46));
            var resultBg = result.gameObject.AddComponent<Image>();
            resultBg.sprite = EmberTheme.Rounded;
            resultBg.type = Image.Type.Sliced;
            resultBg.color = EmberTheme.Hex(0xffa04a, .12f);
            EmberUI.Round(result, EmberTheme.AccentHi, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).raycastTarget = false;
            var resultInner = EmberUI.Round(result, EmberTheme.Hex(0xffa04a, .12f), Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            resultInner.raycastTarget = false;
            var resultIconRect = EmberUI.Rect(result, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            craftResultIcon = resultIconRect.gameObject.AddComponent<RawImage>();
            craftResultIcon.raycastTarget = false;
            craftResultCount = EmberUI.Label(result, "", EmberTheme.BodyFont, 18, Color.white, TextAnchor.LowerRight,
                                             Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-6, 2));
            craftResultCount.fontStyle = FontStyle.Bold;
            var resultButton = result.gameObject.AddComponent<Button>();
            resultButton.targetGraphic = resultInner;
            resultButton.onClick.AddListener(() => TakeCraft(Keyboard.current != null && Keyboard.current.shiftKey.isPressed));
            resultButton.navigation = new Navigation { mode = Navigation.Mode.None };
            craftResultGo = result.gameObject;
            EmberUI.Label(craft, "РЕЗУЛЬТАТ", EmberTheme.BodyFont, 11, EmberTheme.TextMute, TextAnchor.MiddleCenter,
                          new Vector2(0, 1), new Vector2(0, 1), new Vector2(268, -46 - 92), new Vector2(336, -46 - 70));

            // furnace
            var furnace = EmberUI.Rect(panel.transform, new Vector2(0, 1), new Vector2(0, 1),
                                       new Vector2(x, -96 - 214 - 12 - 286 - 12 - 108), new Vector2(x + width, -96 - 214 - 12 - 286 - 12));
            EmberUI.Round(furnace, EmberTheme.Card);
            PanelTitle(furnace, "flame", "Печь");
            Slot(furnace, 54, 24, 46, SlotSize);
            Slot(furnace, 55, 24 + SlotSize + Gap, 46, SlotSize);
            Slot(furnace, 56, 24 + 2 * (SlotSize + Gap) + 20, 46, SlotSize);
            EmberUI.Label(furnace, "сырьё", EmberTheme.BodyFont, 11, EmberTheme.TextMute, TextAnchor.MiddleCenter,
                          new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -74), new Vector2(22 + SlotSize + 2, -46));
            EmberUI.Label(furnace, "топливо", EmberTheme.BodyFont, 11, EmberTheme.TextMute, TextAnchor.MiddleCenter,
                          new Vector2(0, 1), new Vector2(0, 1), new Vector2(22 + SlotSize + Gap - 6, -74), new Vector2(22 + 2 * SlotSize + Gap + 6, -46));

            EmberUI.Ghost(panel.transform, "Вернуть крафт в сумку", ReturnCraft,
                          new Vector2(0, 1), new Vector2(0, 1),
                          new Vector2(x, -96 - 214 - 12 - 286 - 12 - 108 - 12 - 42), new Vector2(x + width, -96 - 214 - 12 - 286 - 12 - 108 - 12), 16);
        }

        void PanelTitle(RectTransform panelRect, string icon, string text)
        {
            EmberUI.Icon(panelRect, icon, EmberTheme.AccentHi, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -34), new Vector2(38, -16));
            var label = EmberUI.Label(panelRect, text.ToUpperInvariant(), EmberTheme.BodyFont, 13, EmberTheme.Text, TextAnchor.MiddleLeft,
                                      new Vector2(0, 1), new Vector2(1, 1), new Vector2(46, -34), new Vector2(-16, -14));
            label.fontStyle = FontStyle.Bold;
        }

        EmberSlotView Slot(RectTransform parent, int index, float x, float y, float size, bool worn = false)
        {
            var rt = EmberUI.Rect(parent, new Vector2(0, 1), new Vector2(0, 1),
                                  new Vector2(x, -y - size), new Vector2(x + size, -y));
            var go = rt.gameObject;
            go.name = "Slot" + index;
            var bg = go.AddComponent<Image>();
            bg.sprite = EmberTheme.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = worn ? EmberTheme.Hex(0xffa04a, .10f) : EmberTheme.Hex(0x000000, .38f);
            bg.raycastTarget = true;

            var iconRect = EmberUI.Rect(go.transform, Vector2.zero, Vector2.one, new Vector2(9, 9), new Vector2(-9, -9));
            var icon = iconRect.gameObject.AddComponent<RawImage>();
            icon.raycastTarget = false;
            icon.enabled = false;

            var count = EmberUI.Label(go.transform, "", EmberTheme.BodyFont, 16, Color.white, TextAnchor.LowerRight,
                                      Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-5, 2));
            count.fontStyle = FontStyle.Bold;
            count.raycastTarget = false;

            var track = EmberUI.Rect(go.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(5, 4), new Vector2(-5, 8));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = EmberTheme.Hex(0x000000, .7f);
            trackImage.raycastTarget = false;
            var fill = EmberUI.Rect(track, Vector2.zero, new Vector2(1, 1), Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            fill.color = EmberTheme.Good;
            fill.raycastTarget = false;
            track.gameObject.SetActive(false);

            var view = go.AddComponent<EmberSlotView>();
            view.index = index;
            view.icon = icon;
            view.count = count;
            view.durabilityTrack = track.gameObject;
            view.durabilityFill = fill;
            view.clicked = (slot, right, shift) => ClickSlot(slot, right, shift);
            view.hovered = ShowHover;
            view.left = () => { if (hoverName) hoverName.text = ""; };
            slots.Add(view);
            return view;
        }

        // ------------------------------------------------------------- behaviour

        void ClickSlot(int index, bool right, bool shift)
        {
            var inv = Inv;
            if (inv == null) return;
            InventoryInteraction.Click(inv, index, right, shift);
            Refresh(true);
        }

        void TakeCraft(bool shift)
        {
            if (game.Session == null) return;
            int made = game.Session.TakeCraft(3, shift);
            if (made <= 0) game.Session.Notice = "Нужны ресурсы и место в сумке.";
            Refresh(true);
        }

        void ReturnCraft()
        {
            var inv = Inv;
            if (inv == null) return;
            if (!CraftingTable.ReturnGrid(inv)) return;
            Refresh(true);
        }

        void ShowHover(int index)
        {
            var inv = Inv;
            if (inv == null || hoverName == null) return;
            var stack = InventoryInteraction.Get(inv, index);
            if (stack == null || stack.count <= 0 || !Items.Exists(stack.item)) { hoverName.text = ""; return; }
            var def = Items.Get(stack.item);
            string text = def.Name;
            if (stack.count > 1) text += "  ×" + stack.count;
            if (def.Durability > 0) text += "   прочность " + stack.durability + " / " + def.Durability;
            hoverName.text = text;
        }

        static Texture2D ItemTexture(int id)
        {
            var tex = Resources.Load<Texture2D>("Generated/Icons/Item" + id);
            if (tex) return tex;
            return Resources.Load<Texture2D>("VoxelIcons/Item" + id);
        }

        public void Toggle() { SetOpen(!Open); }

        public void SetOpen(bool open)
        {
            if (open == Open) return;
            Open = open;
            if (canvas) canvas.gameObject.SetActive(open);
            if (open)
            {
                game.paused = true;
                Time.timeScale = 0f;
                game.SetCursor(false);
                lastRevision = -1;
                Refresh(true);
            }
            else
            {
                HideCursor();
                ReturnCursorToBag();
                game.paused = false;
                Time.timeScale = 1f;
                game.SetCursor(true);
            }
        }

        void ReturnCursorToBag()
        {
            var inv = Inv;
            if (inv == null || inv.cursor == null || inv.cursor.count <= 0) return;
            if (inv.AddStack(inv.cursor)) { inv.cursor = new ItemStack(); inv.revision++; }
        }

        void HideCursor()
        {
            if (cursorIcon) cursorIcon.transform.parent.gameObject.SetActive(false);
        }

        public void Update()
        {
            if (!Open) return;
            var inv = Inv;
            if (inv == null) { SetOpen(false); return; }

            if (inv.revision != lastRevision) Refresh(false);

            bool held = inv.cursor != null && inv.cursor.count > 0;
            var cursorRoot = cursorIcon ? cursorIcon.transform.parent.gameObject : null;
            if (cursorRoot) cursorRoot.SetActive(held);
            if (held)
            {
                var tex = ItemTexture(inv.cursor.item);
                if (cursorIcon.texture != tex) cursorIcon.texture = tex;
                if (cursorCount) cursorCount.text = inv.cursor.count > 1 ? inv.cursor.count.ToString() : "";
                var mouse = Mouse.current;
                if (mouse != null && cursorRoot)
                {
                    Vector2 pos = mouse.position.ReadValue();
                    cursorRoot.transform.position = new Vector3(pos.x, pos.y, 0f);
                }
            }
        }

        void Refresh(bool force)
        {
            var inv = Inv;
            if (inv == null) return;
            lastRevision = inv.revision;

            for (int i = 0; i < slots.Count; i++)
            {
                var view = slots[i];
                var stack = InventoryInteraction.Get(inv, view.index);
                bool has = stack != null && stack.count > 0 && Items.Exists(stack.item);
                if (view.icon)
                {
                    view.icon.enabled = has;
                    if (has)
                    {
                        var tex = ItemTexture(stack.item);
                        if (view.icon.texture != tex) view.icon.texture = tex;
                    }
                }
                if (view.count) view.count.text = has && stack.count > 1 ? stack.count.ToString() : "";
                bool durability = has && Items.Get(stack.item).Durability > 0;
                if (view.durabilityTrack) view.durabilityTrack.SetActive(durability);
                if (durability && view.durabilityFill)
                {
                    float n = Mathf.Clamp01(stack.durability / (float)Items.Get(stack.item).Durability);
                    var rt = view.durabilityFill.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = new Vector2(n, 1);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    view.durabilityFill.color = n > .5f ? EmberTheme.Good : n > .25f ? EmberTheme.Warn : EmberTheme.Danger;
                }
            }

            // crafting result
            if (craftResultIcon)
            {
                var recipe = CraftingTable.Match(inv.grid, 3);
                bool has = recipe != null;
                craftResultIcon.enabled = has;
                if (has)
                {
                    var tex = ItemTexture(recipe.Output);
                    if (craftResultIcon.texture != tex) craftResultIcon.texture = tex;
                }
                if (craftResultCount) craftResultCount.text = has && recipe.Count > 1 ? recipe.Count.ToString() : "";
            }

            // vitals
            var vitals = game.Session != null ? game.Session.Vitals : null;
            if (vitals != null && statFills != null)
            {
                float[] values = { vitals.health / 100f, vitals.hunger / 100f, Equipment.Protection(inv), Mathf.InverseLerp(30f, 41f, vitals.temperature), vitals.air / 100f };
                string[] texts =
                {
                    Mathf.RoundToInt(vitals.health) + "%",
                    Mathf.RoundToInt(vitals.hunger) + "%",
                    Mathf.RoundToInt(Equipment.Protection(inv) * 100f) + "%",
                    Mathf.RoundToInt(vitals.temperature) + "°",
                    Mathf.RoundToInt(vitals.air) + "%"
                };
                for (int i = 0; i < statFills.Length; i++)
                {
                    var rt = statFills[i].rectTransform;
                    rt.anchorMax = new Vector2(Mathf.Clamp01(values[i]), 1);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    if (statValues[i]) statValues[i].text = texts[i];
                }
            }
        }
    }

    /// <summary>One inventory cell. Click semantics match InventoryInteraction.</summary>
    public sealed class EmberSlotView : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler,
                                        UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public int index;
        public RawImage icon;
        public Text count;
        public GameObject durabilityTrack;
        public Image durabilityFill;
        public Action<int, bool, bool> clicked;
        public Action<int> hovered;
        public Action left;

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right)
            {
                if (clicked != null) clicked(index, true, Shift());
                return;
            }
            if (clicked != null) clicked(index, false, Shift());
        }

        static bool Shift()
        {
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.shiftKey.isPressed;
        }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { if (hovered != null) hovered(index); }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { if (left != null) left(); }
    }

    /// <summary>Full-screen click catcher used to close overlays.</summary>
    public sealed class EmberCloseCatcher : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public Action onClick;
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { if (onClick != null) onClick(); }
    }
}
