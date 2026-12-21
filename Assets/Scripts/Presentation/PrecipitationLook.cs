namespace LestingCraft.Presentation
{
    /// <summary>
    /// Visual identity of falling precipitation. WeatherSample only says "it is raining / snowing
    /// / storming"; this says what the falling stuff actually looks like in that realm, so soot
    /// over Emberfall does not arrive as bright blue water streaks.
    /// </summary>
    public enum PrecipitationStyle
    {
        WaterRain = 0,
        Snow = 1,
        /// <summary>Dark, slow, tumbling flakes of soot and ash.</summary>
        Ash = 2,
        /// <summary>Fine spore-laden drizzle: greenish, slow, low opacity.</summary>
        Spores = 3,
        /// <summary>Heavy monsoonal drops: long, fast, bright.</summary>
        Monsoon = 4,
        /// <summary>Cryogenic methane drizzle: orange tint, thick, slow.</summary>
        Methane = 5,
        /// <summary>Iron-oxide dust falling out of a thin Martian sky.</summary>
        Dust = 6
    }

    public readonly struct PrecipitationLook
    {
        public readonly PrecipitationStyle Style;
        /// <summary>Streak/flake length multiplier.</summary>
        public readonly float Length;
        /// <summary>Fall speed multiplier applied to the base rain (-26) / snow (-1.7) velocity.</summary>
        public readonly float Fall;
        /// <summary>Size multiplier.</summary>
        public readonly float Size;
        /// <summary>Straight down (rain streaks) vs tumbling flakes.</summary>
        public readonly bool Flakes;
        /// <summary>Channel values 0..1 for the particle tint at full opacity.</summary>
        public readonly float R, G, B, Alpha;

        public PrecipitationLook(PrecipitationStyle style, float length, float fall, float size,
            bool flakes, float r, float g, float b, float alpha)
        {
            Style = style; Length = length; Fall = fall; Size = size; Flakes = flakes;
            R = r; G = g; B = b; Alpha = alpha;
        }

        /// <summary>
        /// True when the look tumbles like a flake rather than streaking like a drop. Driving the
        /// renderer mode from here keeps the two in step instead of them being decided twice.
        /// </summary>
        public bool Billboard { get { return Flakes; } }
    }

    /// <summary>
    /// Realm → precipitation look. Only realms where precipitation actually reaches the ground
    /// (see RealmSoundscape.WeatherReaches) have a distinctive look; airless and sealed realms
    /// still resolve to the default so a stray sample can never spawn bright water rain in vacuum.
    /// </summary>
    public static class PrecipitationLooks
    {
        /// <summary>Overworld rain: the default water streaks.</summary>
        public static PrecipitationLook Rain()
        {
            return new PrecipitationLook(PrecipitationStyle.WaterRain, 1f, 1f, 1f, false,
                .68f, .80f, .90f, .32f);
        }

        /// <summary>Snow: tumbling flakes tinted like the rain path.</summary>
        public static PrecipitationLook Resolve(bool snowing)
        {
            var look = Rain();
            if (!snowing) return look;
            return new PrecipitationLook(PrecipitationStyle.Snow, look.Length * .9f, look.Fall * .55f,
                look.Size * 1.2f, true, look.R * .85f + .15f, look.G * .85f + .15f, look.B * .85f + .15f,
                look.Alpha + .15f);
        }

        /// <summary>Precipitation shows whenever the terrain world actually has it falling.</summary>
        public static bool Visible(float precipitation)
        {
            return precipitation > .01f;
        }
    }
}
