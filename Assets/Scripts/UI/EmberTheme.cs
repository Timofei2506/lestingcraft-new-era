using UnityEngine;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Ember theme: obsidian surfaces, one amber accent, soft rounded cards.
    /// Single source of truth for the menu, pause, HUD and inventory so the whole
    /// product reads as one interface. Values mirror Design/UI-Concept (styles.css).
    /// </summary>
    public static class EmberTheme
    {
        public static Color Hex(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }

        // surfaces
        public static readonly Color Bg = Hex(0x070506, .96f);
        public static readonly Color Panel = Hex(0x151013, .93f);
        public static readonly Color PanelAlt = Hex(0x1a1417, .95f);
        public static readonly Color Card = Hex(0xffffff, .035f);
        public static readonly Color CardHot = Hex(0xffffff, .055f);
        public static readonly Color Line = Hex(0xffffff, .085f);
        public static readonly Color LineSoft = Hex(0xffffff, .045f);
        public static readonly Color Scrim = Hex(0x070405, .72f);

        // text
        public static readonly Color Text = Hex(0xf6eeea);
        public static readonly Color TextDim = Hex(0xa2949a);
        public static readonly Color TextMute = Hex(0x7b6f75);

        // accent
        public static readonly Color Accent = Hex(0xff7a18);
        public static readonly Color AccentHi = Hex(0xffa04a);
        public static readonly Color AccentDeep = Hex(0xd4540a);
        public static readonly Color Danger = Hex(0xe2564a);
        public static readonly Color Good = Hex(0x5ed17a);
        public static readonly Color Warn = Hex(0xffb648);
        public static readonly Color BarBg = Hex(0x000000, .45f);

        // ------------------------------------------------------------------ fonts

        static Font titleFont, bodyFont;

        public static Font TitleFont
        {
            get
            {
                if (!titleFont) titleFont = Load("UI/Unbounded");
                return titleFont;
            }
        }

        public static Font BodyFont
        {
            get
            {
                if (!bodyFont) bodyFont = Load("UI/Manrope");
                return bodyFont;
            }
        }

        static Font Load(string path)
        {
            var font = Resources.Load<Font>(path);
            if (font) return font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // ---------------------------------------------------------------- sprites

        static Sprite rounded, pill, dot;

        /// <summary>18 px rounded rectangle, used sliced by every card and button.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (!rounded) rounded = MakeRounded(64, 18);
                return rounded;
            }
        }

        public static Sprite Pill
        {
            get
            {
                if (!pill) pill = MakeRounded(48, 22);
                return pill;
            }
        }

        public static Sprite Dot
        {
            get
            {
                if (!dot) dot = MakeRounded(16, 8);
                return dot;
            }
        }

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "EmberRounded" + size + "_" + radius;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fx = x + .5f, fy = y + .5f;
                    float cx = Mathf.Clamp(fx, radius, size - radius);
                    float cy = Mathf.Clamp(fy, radius, size - radius);
                    float d = Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy));
                    float a = Mathf.Clamp01(radius + .5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Sprite VerticalGradient(Color bottom, Color top)
        {
            const int h = 128;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[h];
            for (int i = 0; i < h; i++)
            {
                px[i] = Color.Lerp(bottom, top, i / (h - 1f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(.5f, .5f), 100f);
        }

        public static Sprite HorizontalGradient(Color left, Color right)
        {
            const int w = 128;
            var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[w];
            for (int i = 0; i < w; i++)
            {
                px[i] = Color.Lerp(left, right, i / (w - 1f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(.5f, .5f), 100f);
        }

        /// <summary>The soft amber bloom under primary buttons and the active nav item.</summary>
        public static Sprite AmberButton { get { return VerticalGradient(Hex(0xe0610a), Hex(0xff9236)); } }

        public static Sprite AmberActive { get { return HorizontalGradient(Hex(0xff7e20, .92f), Hex(0xd6540a, .12f)); } }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }

    /// <summary>
    /// 64×64 player skin built in code (classic Minecraft layout) so the inventory
    /// preview needs no imported asset and never depends on importer settings.
    /// </summary>
    public static class EmberSkin
    {
        public const int Size = 64;

        static readonly Color SkinTone = new Color32(216, 162, 126, 255);
        static readonly Color SkinShade = new Color32(203, 153, 119, 255);
        static readonly Color Hair = new Color32(53, 38, 28, 255);
        static readonly Color Shirt = new Color32(64, 94, 72, 255);
        static readonly Color ShirtDark = new Color32(48, 70, 54, 255);
        static readonly Color Pants = new Color32(46, 50, 57, 255);
        static readonly Color PantsDark = new Color32(36, 40, 46, 255);
        static readonly Color Boot = new Color32(115, 78, 47, 255);
        static readonly Color Belt = new Color32(236, 200, 108, 255);
        static readonly Color Eye = new Color32(250, 250, 245, 255);
        static readonly Color Iris = new Color32(70, 110, 160, 255);

        static Texture2D tex;

        public static Texture2D Texture
        {
            get
            {
                if (!tex) tex = Build();
                return tex;
            }
        }

        static void Box(Color32[] px, int x, int y, int w, int h, Color c)
        {
            var col = (Color32)c;
            for (int yy = y; yy < y + h; yy++)
            {
                if (yy < 0 || yy >= Size) continue;
                for (int xx = x; xx < x + w; xx++)
                {
                    if (xx < 0 || xx >= Size) continue;
                    px[yy * Size + xx] = col;
                }
            }
        }

        static Texture2D Build()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.name = "EmberPlayerSkin";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Point;
            var px = new Color32[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);

            // head
            Box(px, 8, 0, 8, 8, Hair);
            Box(px, 16, 0, 8, 8, Hair);
            Box(px, 0, 8, 8, 8, Hair);
            Box(px, 16, 8, 8, 8, Hair);
            Box(px, 24, 8, 8, 8, Hair);
            Box(px, 8, 8, 8, 8, SkinTone);
            Box(px, 8, 8, 8, 2, Hair);
            Box(px, 10, 11, 2, 2, Eye);
            Box(px, 11, 11, 1, 1, Iris);
            Box(px, 13, 11, 2, 2, Eye);
            Box(px, 14, 11, 1, 1, Iris);
            Box(px, 10, 14, 3, 1, SkinShade);

            // body
            Box(px, 20, 16, 8, 4, ShirtDark);
            Box(px, 28, 16, 8, 4, ShirtDark);
            Box(px, 16, 20, 4, 12, ShirtDark);
            Box(px, 28, 20, 4, 12, ShirtDark);
            Box(px, 32, 20, 8, 12, Shirt);
            Box(px, 20, 20, 8, 12, Shirt);
            Box(px, 23, 24, 2, 8, Belt);
            Box(px, 20, 29, 8, 2, Boot);

            // right arm
            Box(px, 44, 16, 4, 4, ShirtDark);
            Box(px, 48, 16, 4, 4, ShirtDark);
            Box(px, 40, 20, 4, 12, Shirt);
            Box(px, 44, 20, 4, 12, Shirt);
            Box(px, 48, 20, 4, 12, Shirt);
            Box(px, 52, 20, 4, 12, Shirt);
            Box(px, 40, 29, 4, 3, SkinShade);
            Box(px, 44, 29, 4, 3, SkinShade);
            Box(px, 48, 29, 4, 3, SkinShade);
            Box(px, 52, 29, 4, 3, SkinShade);

            // right leg
            Box(px, 4, 16, 4, 4, PantsDark);
            Box(px, 8, 16, 4, 4, PantsDark);
            Box(px, 0, 20, 4, 12, Pants);
            Box(px, 4, 20, 4, 12, Pants);
            Box(px, 8, 20, 4, 12, Pants);
            Box(px, 12, 20, 4, 12, Pants);
            Box(px, 0, 29, 4, 3, Boot);
            Box(px, 4, 29, 4, 3, Boot);
            Box(px, 8, 29, 4, 3, Boot);
            Box(px, 12, 29, 4, 3, Boot);

            // left arm
            Box(px, 36, 48, 4, 4, ShirtDark);
            Box(px, 40, 48, 4, 4, ShirtDark);
            Box(px, 32, 52, 4, 12, Shirt);
            Box(px, 36, 52, 4, 12, Shirt);
            Box(px, 40, 52, 4, 12, Shirt);
            Box(px, 44, 52, 4, 12, Shirt);
            Box(px, 32, 61, 4, 3, SkinShade);
            Box(px, 36, 61, 4, 3, SkinShade);
            Box(px, 40, 61, 4, 3, SkinShade);
            Box(px, 44, 61, 4, 3, SkinShade);

            // left leg
            Box(px, 20, 48, 4, 4, PantsDark);
            Box(px, 24, 48, 4, 4, PantsDark);
            Box(px, 16, 52, 4, 12, Pants);
            Box(px, 20, 52, 4, 12, Pants);
            Box(px, 24, 52, 4, 12, Pants);
            Box(px, 28, 52, 4, 12, Pants);
            Box(px, 16, 61, 4, 3, Boot);
            Box(px, 20, 61, 4, 3, Boot);
            Box(px, 24, 61, 4, 3, Boot);
            Box(px, 28, 61, 4, 3, Boot);

            texture.SetPixels32(px);
            texture.Apply();
            return texture;
        }
    }
}
