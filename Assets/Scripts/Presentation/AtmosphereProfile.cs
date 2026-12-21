using UnityEngine;

namespace LestingCraft.Presentation
{
    /// <summary>One participating-medium pass, not linear fog plus volumetric fog stacked together.</summary>
    public static class AtmosphereProfile
    {
        /// <param name="mist">Golden-hour ground mist 0..1: calm dawn/dusk air pooling over
        /// low ground and water. It thickens the same height-fog falloff the volumetric
        /// pass already applies, so mist stays a lake/valley layer instead of global haze.</param>
        public static float Density(float rain,float underwater=0,float mist=0)
            =>Mathf.Lerp(.00035f+Mathf.Clamp01(rain)*.0025f+Mathf.Clamp01(mist)*.0016f,.16f,Mathf.Clamp01(underwater));
        public static float OpacityAt(float distance,float rain)
            =>1-Mathf.Exp(-Density(rain)*Mathf.Max(0,distance-1.5f));
    }
}
