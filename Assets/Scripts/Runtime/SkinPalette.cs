using System.Text;
namespace LestingCraft.Gameplay
{
    /// <summary>Avatar tint helpers (three #rrggbb colours). Preserved from the removed
    /// cloud account models because CharacterVisual/LocalPlayerAppearance still tint
    /// the local avatar with it; no network or store involved.</summary>
    public static class SkinPalette
    {
        public static readonly string[] Default = { "#c8b48a", "#4b6b5c", "#231a14" };
        public const int Colors = 3;

        public static string[] Sanitize(string[] palette)
        {
            var result = new string[Colors];
            for (int i = 0; i < Colors; i++)
                result[i] = Valid(palette != null && i < palette.Length ? palette[i] : null) ? Normalize(palette[i]) : Default[i];
            return result;
        }

        public static bool Valid(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length != 7 || hex[0] != '#') return false;
            for (int i = 1; i < 7; i++)
            {
                char c = hex[i];
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!ok) return false;
            }
            return true;
        }

        static string Normalize(string hex)
        {
            if (!Valid(hex)) return null;
            var text = new StringBuilder("#");
            for (int i = 1; i < 7; i++) text.Append(char.ToLowerInvariant(hex[i]));
            return text.ToString();
        }

        /// <summary>0..1 channel from a #rrggbb string, used to tint the avatar.</summary>
        public static float Channel(string hex, int channel)
        {
            string clean = Valid(hex) ? hex : Default[0];
            if (channel < 0 || channel > 2) return 0f;
            int start = 1 + channel * 2;
            int value = Hex(clean[start]) * 16 + Hex(clean[start + 1]);
            return value / 255f;
        }

        static int Hex(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return 0;
        }
    }
}
