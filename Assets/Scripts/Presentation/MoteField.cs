namespace LestingCraft.Presentation
{
    /// <summary>What a realm's ground-level motes are made of. Picks colour, size and motion.</summary>
    public enum MoteKind
    {
        /// <summary>No motes (enclosed or vacuum interiors where nothing drifts).</summary>
        None = 0,
        Pollen = 1,
        Ash = 2,
        Snow = 3,
        Dust = 4,
        Crystal = 5,
        Suction = 6,
        Bio = 7,
        Salt = 8,
        Void = 9,
        Ember = 10
    }

    /// <summary>
    /// A realm's ground-level ambient particle look: what drifts in front of the camera when
    /// nothing is falling from the sky. Engine-free so the whole table is verifiable headless,
    /// and deliberately separate from weather — weather is precipitation, this is atmosphere.
    /// </summary>
    public readonly struct MoteProfile
    {
        public readonly MoteKind Kind;
        /// <summary>Motes per second at full density, before weather damping.</summary>
        public readonly float Rate;
        /// <summary>Particle size in world units (min, max).</summary>
        public readonly float SizeMin, SizeMax;
        /// <summary>Rising (+) or falling (-) drift in m/s.</summary>
        public readonly float Vertical;
        /// <summary>Horizontal drift in m/s.</summary>
        public readonly float Lateral;
        /// <summary>Half-extent of the spawning box around the camera.</summary>
        public readonly float Box;
        /// <summary>Body colour, 0..1 sRGB.</summary>
        public readonly float R, G, B;
        /// <summary>Alpha at full density.</summary>
        public readonly float Alpha;
        /// <summary>Additive blending: motes are light, not dust.</summary>
        public readonly bool Additive;
        /// <summary>Motes brighten with the surface glow of the realm (night-only shimmer).</summary>
        public readonly bool FollowsGlow;

        public MoteProfile(MoteKind kind, float rate, float sizeMin, float sizeMax, float vertical,
            float lateral, float box, float r, float g, float b, float alpha, bool additive, bool followsGlow)
        {
            Kind = kind; Rate = rate; SizeMin = sizeMin; SizeMax = sizeMax;
            Vertical = vertical; Lateral = lateral; Box = box;
            R = r; G = g; B = b; Alpha = alpha; Additive = additive; FollowsGlow = followsGlow;
        }

        public bool Active { get { return Kind != MoteKind.None && Rate > 0f; } }
    }

    /// <summary>
    /// Realm → motes table. Also folds in weather: an active rain or snow storm damps the
    /// ground motes (they would be invisible behind the precipitation anyway) and heavy wind
    /// pushes the drift sideways, so the same realm reads differently in calm and in storm.
    /// </summary>
    public static class MoteField
    {
        /// <summary>The single natural world's mote profile: warm pollen drifting on ground air.</summary>
        public static MoteProfile For()
        {
            return new MoteProfile(MoteKind.Pollen, 14f, .010f, .022f, .28f, .40f, 16f,
                1f, .96f, .72f, .42f, false, false);
        }

        /// <summary>
        /// Final per-frame look after weather is folded in: precipitation damps the motes,
        /// wind stretches the lateral drift.
        /// </summary>
        public static MoteProfile Resolve(float precipitation, float wind, float glow, bool sheltered)
        {
            var p = For();
            if (sheltered) precipitation *= .35f;
            float weatherDamp = 1f - Clamp01(precipitation) * .80f;
            float rate = p.Rate * weatherDamp;
            float alpha = p.Alpha * (0.35f + 0.65f * weatherDamp);
            float lateral = p.Lateral + Clamp01(wind) * 1.6f * (p.Lateral < 0f ? -1f : 1f);
            return new MoteProfile(p.Kind, rate, p.SizeMin, p.SizeMax, p.Vertical, lateral, p.Box,
                p.R, p.G, p.B, alpha, p.Additive, p.FollowsGlow);
        }

        /// <summary>Upper bound on live particles, so the system can never overrun its budget.</summary>
        public static int MaxParticles(MoteProfile p)
        {
            if (!p.Active) return 0;
            // Lifetime is fixed at 6 s in the consumer; keep a 25% headroom for rain damping.
            int budget = (int)(p.Rate * 6f * 1.25f) + 8;
            return budget > 400 ? 400 : budget;
        }

        /// <summary>Explicitly no motes (vacuum EVA, sealed interiors) without going through a realm id.</summary>
        public static MoteProfile NoneProfile
        {
            get { return new MoteProfile(MoteKind.None, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, false, false); }
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    }
}
