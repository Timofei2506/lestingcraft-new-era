using System;
using UnityEngine;

namespace LestingCraft.Presentation
{
    /// <summary>Pure, cyclic lighting sample for the single natural world: sun/moon cycle and horizon/zenith/water tints derived from clock, clouds and precipitation.</summary>
    public readonly struct AtmosphereLighting
    {
        public readonly Vector3 SunDirection, MoonDirection;
        public readonly Color Zenith, Horizon, SunColor, AmbientSky, AmbientEquator, AmbientGround, ShallowWater, DeepWater;
        public readonly float Daylight, DirectIntensity, SolarAngle, WaterReflection;
        public readonly bool MoonIsPrimary;

        AtmosphereLighting(double clock, float clouds, float precipitation)
        {
            float hour = (float)((clock / 1200 - Math.Floor(clock / 1200)) * 24);
            SolarAngle = hour * 15 - 90;
            SunDirection = -(Quaternion.Euler(SolarAngle, -32, 0) * Vector3.forward);
            MoonDirection = -SunDirection;
            float elevation = SunDirection.y;
            Daylight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.13f, .25f, elevation));
            float daylightBeam = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.025f, .30f, elevation));
            float golden = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .48f, elevation))) * Daylight;
            MoonIsPrimary = elevation < -.025f;

            var daySky = new Color(.070f, .335f, .79f);
            var dayHorizon = new Color(.42f, .72f, .93f);
            var nightSky = new Color(.007f, .015f, .042f);
            var nightHorizon = new Color(.030f, .050f, .090f);
            var warm = new Color(1f, .54f, .24f);
            var noon = new Color(1f, .965f, .88f);

            // Crystal-clear sunlit turquoise shallows transitioning into rich azure sea.
            ShallowWater = new Color(.13f, .72f, .79f);
            DeepWater = new Color(.035f, .27f, .58f);
            WaterReflection = 1f;

            float effClouds = clouds;
            float effPrecip = precipitation;
            float overcast = Mathf.Clamp01(Mathf.Max(0f, effClouds - .26f) * .48f + effPrecip * .46f);

            Zenith = Color.Lerp(nightSky, Color.Lerp(daySky, new Color(.28f, .36f, .46f), overcast), Daylight);
            Horizon = Color.Lerp(nightHorizon, Color.Lerp(dayHorizon, new Color(.44f, .51f, .58f), overcast), Daylight);
            // Warm golden-hour glow along the horizon when the sun is low.
            Horizon = Color.Lerp(Horizon, new Color(1f, .72f, .36f), golden * (1 - overcast) * .56f);
            Horizon = Color.Lerp(Horizon, new Color(.88f, .42f, .22f), golden * (1 - overcast) * .16f);
            SunColor = MoonIsPrimary ? new Color(.46f, .60f, .88f) : Color.Lerp(noon, warm, golden * .82f);
            DirectIntensity = (MoonIsPrimary ? .10f : Mathf.Lerp(.10f, 1.95f, daylightBeam)) * (1 - overcast * .65f);
            // Bright, warm, sky-filled ambient bounce so shadows stay colorful and inviting instead of muddy black.
            AmbientSky = Color.Lerp(new Color(.030f, .048f, .088f), Color.Lerp(daySky, dayHorizon, .64f) * 1.02f, Daylight);
            AmbientEquator = Color.Lerp(new Color(.018f, .026f, .044f), Color.Lerp(dayHorizon, new Color(.38f, .48f, .36f), .52f), Daylight);
            AmbientGround = Color.Lerp(new Color(.009f, .013f, .022f), new Color(.20f, .25f, .16f), Daylight);

        }

        public static AtmosphereLighting At(double clock, float clouds, float precipitation)
            => new AtmosphereLighting(clock, Mathf.Clamp01(clouds), Mathf.Clamp01(precipitation));

        public void Apply(Light primary, double clock)
        {
            if (primary)
            {
                primary.transform.rotation = Quaternion.Euler(SolarAngle + (MoonIsPrimary ? 180 : 0), -32, 0);
                primary.color = SunColor;
                primary.intensity = DirectIntensity;
            }
            RenderSettings.ambientSkyColor = AmbientSky;
            RenderSettings.ambientEquatorColor = AmbientEquator;
            RenderSettings.ambientGroundColor = AmbientGround;
            RenderSettings.fogColor = Horizon;
            Shader.SetGlobalColor("_EnvironmentZenith", Zenith);
            Shader.SetGlobalColor("_EnvironmentHorizon", Horizon);
            Shader.SetGlobalVector("_EnvironmentSunDirection", SunDirection);
            Shader.SetGlobalVector("_EnvironmentMoonDirection", MoonDirection);
            Shader.SetGlobalColor("_EnvironmentSunColor", MoonIsPrimary ? new Color(1, .78f, .52f) : SunColor);
            Shader.SetGlobalFloat("_EnvironmentDaylight", Daylight);
            Shader.SetGlobalFloat("_EnvironmentTime", (float)(clock % 86400));
            Shader.SetGlobalColor("_EnvironmentShallowWater", ShallowWater);
            Shader.SetGlobalColor("_EnvironmentDeepWater", DeepWater);
            Shader.SetGlobalFloat("_EnvironmentWaterReflection", WaterReflection);
            // Point light the sky effect at the world's own horizon colour so the
            // atmosphere picks up the same tint instead of staying a fixed colour.
            var skyTint = Horizon * .55f + AmbientEquator * .45f;
            Shader.SetGlobalColor("_LCSkyTint", skyTint);
            // The single earth world has no lightning realms, so the strike flash stays 0;
            // the packet remains declared for shaders that consume _LCStormFlash.
            Shader.SetGlobalFloat("_LCStormFlash", 0f);
        }

    }
}
