using System.Collections.Generic;
using UnityEngine;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Procedural 64×64 line icons drawn once at runtime. Keeps the menu free of
    /// sprite imports and guarantees that every icon matches the 1.7 px stroke of
    /// the concept instead of mixing third-party icon packs.
    /// </summary>
    public static class EmberIcons
    {
        const int Size = 64;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string name)
        {
            Texture2D tex;
            if (cache.TryGetValue(name, out tex) && tex) return tex;
            var painter = new Painter(Size);
            if (!Draw(name, painter)) return null;
            tex = painter.Build("EmberIcon_" + name);
            cache[name] = tex;
            return tex;
        }

        static bool Draw(string name, Painter p)
        {
            switch (name)
            {
                case "home":
                    p.Stroke(.14f, .46f, .5f, .84f, 2f);
                    p.Stroke(.86f, .46f, .5f, .84f, 2f);
                    p.Stroke(.24f, .43f, .24f, .14f, 2f);
                    p.Stroke(.24f, .14f, .76f, .14f, 2f);
                    p.Stroke(.76f, .14f, .76f, .43f, 2f);
                    p.Stroke(.42f, .14f, .42f, .4f, 2f);
                    p.Stroke(.42f, .4f, .58f, .4f, 2f);
                    p.Stroke(.58f, .4f, .58f, .14f, 2f);
                    return true;
                case "play":
                    p.Poly(.36f, .82f, .36f, .18f, .82f, .5f);
                    return true;
                case "globe":
                    p.Ring(.5f, .5f, .34f, 2f);
                    p.Stroke(.16f, .5f, .84f, .5f, 2f);
                    p.Ring(.5f, .5f, .16f, 1.6f, 2.4f, -1.15f);
                    p.Ring(.5f, .5f, .16f, 1.6f, 1.15f);
                    return true;
                case "bag":
                    p.Stroke(.2f, .5f, .8f, .5f, 2f);
                    p.Stroke(.2f, .5f, .2f, .16f, 2f);
                    p.Stroke(.8f, .5f, .8f, .16f, 2f);
                    p.Stroke(.2f, .16f, .8f, .16f, 2f);
                    p.Ring(.5f, .58f, .17f, 2f, 1.6f, 3.1f);
                    return true;
                case "gear":
                    p.Ring(.5f, .5f, .28f, 2f);
                    p.Ring(.5f, .5f, .1f, 2f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        p.Stroke(.5f + Mathf.Cos(a) * .3f, .5f + Mathf.Sin(a) * .3f,
                                 .5f + Mathf.Cos(a) * .43f, .5f + Mathf.Sin(a) * .43f, 2.4f);
                    }
                    return true;
                case "exit":
                    p.Stroke(.58f, .16f, .84f, .16f, 2f);
                    p.Stroke(.84f, .16f, .84f, .84f, 2f);
                    p.Stroke(.84f, .84f, .58f, .84f, 2f);
                    p.Stroke(.14f, .5f, .62f, .5f, 2f);
                    p.Stroke(.14f, .5f, .32f, .68f, 2f);
                    p.Stroke(.14f, .5f, .32f, .32f, 2f);
                    return true;
                case "back":
                    p.Stroke(.62f, .2f, .32f, .5f, 2.2f);
                    p.Stroke(.32f, .5f, .62f, .8f, 2.2f);
                    return true;
                case "chevron":
                    p.Stroke(.4f, .2f, .68f, .5f, 2.2f);
                    p.Stroke(.68f, .5f, .4f, .8f, 2.2f);
                    return true;
                case "bell":
                    p.Ring(.5f, .46f, .28f, 2f, .32f, 2.82f);
                    p.Stroke(.22f, .62f, .78f, .62f, 2f);
                    p.Dot(.5f, .2f, .09f);
                    return true;
                case "users":
                    p.Ring(.38f, .62f, .18f, 2f);
                    p.Ring(.38f, .18f, .3f, 2f, .35f, 2.79f);
                    p.Ring(.74f, .58f, .13f, 1.8f);
                    p.Stroke(.66f, .2f, .92f, .2f, 1.8f);
                    return true;
                case "star":
                    {
                        var pts = new List<float>();
                        for (int i = 0; i < 10; i++)
                        {
                            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                            float r = i % 2 == 0 ? .42f : .18f;
                            pts.Add(.5f + Mathf.Cos(a) * r);
                            pts.Add(.5f + Mathf.Sin(a) * r);
                        }
                        p.Poly(pts.ToArray());
                    }
                    return true;
                case "pause":
                    p.FillRect(.32f, .2f, .44f, .8f);
                    p.FillRect(.56f, .2f, .68f, .8f);
                    return true;
                case "plus":
                    p.Stroke(.5f, .2f, .5f, .8f, 2.4f);
                    p.Stroke(.2f, .5f, .8f, .5f, 2.4f);
                    return true;
                case "arrow":
                    p.Stroke(.16f, .5f, .8f, .5f, 2.2f);
                    p.Stroke(.8f, .5f, .6f, .7f, 2.2f);
                    p.Stroke(.8f, .5f, .6f, .3f, 2.2f);
                    return true;
                case "trash":
                    p.Stroke(.16f, .72f, .84f, .72f, 2f);
                    p.Stroke(.4f, .84f, .6f, .84f, 2f);
                    p.Stroke(.26f, .72f, .32f, .16f, 2f);
                    p.Stroke(.74f, .72f, .68f, .16f, 2f);
                    p.Stroke(.32f, .16f, .68f, .16f, 2f);
                    p.Stroke(.42f, .6f, .44f, .28f, 1.6f);
                    p.Stroke(.58f, .6f, .56f, .28f, 1.6f);
                    return true;
                case "pencil":
                    p.Stroke(.2f, .2f, .52f, .52f, 2.4f);
                    p.Poly(.14f, .86f, .3f, .68f, .32f, .84f);
                    p.Stroke(.5f, .54f, .78f, .26f, 2.4f);
                    return true;
                case "save":
                    p.Stroke(.22f, .16f, .78f, .16f, 2f);
                    p.Stroke(.22f, .16f, .22f, .84f, 2f);
                    p.Stroke(.78f, .16f, .78f, .84f, 2f);
                    p.Stroke(.22f, .84f, .78f, .84f, 2f);
                    p.Stroke(.36f, .84f, .36f, .56f, 2f);
                    p.Stroke(.64f, .84f, .64f, .56f, 2f);
                    p.Stroke(.36f, .56f, .64f, .56f, 2f);
                    return true;
                case "heart":
                    p.Ring(.37f, .62f, .16f, 2.2f);
                    p.Ring(.63f, .62f, .16f, 2.2f);
                    p.Poly(.2f, .62f, .8f, .62f, .5f, .18f);
                    return true;
                case "shield":
                    p.Poly(.32f, .88f, .68f, .88f, .68f, .5f, .5f, .14f, .32f, .5f);
                    return true;
                case "clock":
                    p.Ring(.5f, .5f, .36f, 2f);
                    p.Stroke(.5f, .5f, .5f, .74f, 2f);
                    p.Stroke(.5f, .5f, .68f, .42f, 2f);
                    return true;
                case "blocks":
                    p.Poly(.5f, .9f, .86f, .68f, .5f, .46f, .14f, .68f);
                    p.Stroke(.14f, .68f, .14f, .26f, 2f);
                    p.Stroke(.86f, .68f, .86f, .26f, 2f);
                    p.Stroke(.5f, .46f, .5f, .1f, 2f);
                    p.Poly(.5f, .1f, .14f, .26f, .5f, .46f, .86f, .26f);
                    return true;
                case "pick":
                    p.Stroke(.18f, .16f, .66f, .64f, 2.2f);
                    p.Ring(.62f, .68f, .26f, 2.2f, 1.5f, 3.0f);
                    return true;
                case "sword":
                    p.Stroke(.24f, .76f, .72f, .24f, 2.4f);
                    p.Stroke(.5f, .62f, .76f, .36f, 2.4f);
                    p.Stroke(.3f, .5f, .5f, .7f, 2.4f);
                    p.Dot(.24f, .76f, .07f);
                    return true;
                case "craft":
                    p.Rect(.16f, .52f, .44f, .84f, 2f);
                    p.Rect(.56f, .52f, .84f, .84f, 2f);
                    p.Rect(.16f, .16f, .44f, .44f, 2f);
                    p.Rect(.56f, .16f, .84f, .44f, 2f);
                    return true;
                case "rotate":
                    p.Ring(.5f, .5f, .32f, 2.2f, .5f, 4.4f);
                    p.Stroke(.78f, .78f, .9f, .62f, 2.2f);
                    p.Stroke(.78f, .78f, .62f, .72f, 2.2f);
                    return true;
                case "coin":
                    p.Ring(.5f, .62f, .34f, 2f);
                    p.Ring(.5f, .62f, .16f, 1.6f);
                    p.Stroke(.14f, .38f, .14f, .2f, 2f);
                    p.Stroke(.86f, .38f, .86f, .2f, 2f);
                    return true;
                case "flame":
                    p.Poly(.5f, .92f, .74f, .56f, .66f, .3f, .5f, .12f, .34f, .3f, .26f, .56f);
                    p.Poly(.5f, .6f, .6f, .42f, .5f, .24f, .4f, .42f);
                    return true;
                case "dots":
                    p.Dot(.5f, .8f, .08f);
                    p.Dot(.5f, .5f, .08f);
                    p.Dot(.5f, .2f, .08f);
                    return true;
                case "search":
                    p.Ring(.44f, .62f, .26f, 2.2f);
                    p.Stroke(.62f, .42f, .86f, .16f, 2.4f);
                    return true;
                case "trophy":
                    p.Poly(.34f, .84f, .66f, .84f, .6f, .5f, .5f, .42f, .4f, .5f);
                    p.Ring(.3f, .72f, .12f, 1.8f, 1.9f, 4.2f);
                    p.Ring(.7f, .72f, .12f, 1.8f, -1.2f, 1.1f);
                    p.Stroke(.5f, .42f, .5f, .2f, 2f);
                    p.Stroke(.34f, .18f, .66f, .18f, 2f);
                    return true;
                case "hammer":
                    p.Stroke(.22f, .22f, .62f, .62f, 2.4f);
                    p.Poly(.56f, .82f, .82f, .56f, .68f, .42f, .42f, .68f);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Tiny AA rasteriser: shapes are drawn in a 0..1 box, y up.</summary>
        sealed class Painter
        {
            readonly int size;
            readonly float[] cov;

            public Painter(int size)
            {
                this.size = size;
                cov = new float[size * size];
            }

            void Plot(int x, int y, float c)
            {
                if (x < 0 || y < 0 || x >= size || y >= size || c <= 0f) return;
                int i = y * size + x;
                if (c > cov[i]) cov[i] = Mathf.Clamp01(c);
            }

            float Px(float v) { return v * size; }

            public void Dot(float x, float y, float r)
            {
                float cx = Px(x), cy = Px(y), rr = Px(r);
                int minX = Mathf.FloorToInt(cx - rr - 1), maxX = Mathf.CeilToInt(cx + rr + 1);
                int minY = Mathf.FloorToInt(cy - rr - 1), maxY = Mathf.CeilToInt(cy + rr + 1);
                for (int py = minY; py <= maxY; py++)
                {
                    for (int px = minX; px <= maxX; px++)
                    {
                        float d = Mathf.Sqrt((px + .5f - cx) * (px + .5f - cx) + (py + .5f - cy) * (py + .5f - cy));
                        Plot(px, py, rr + .5f - d);
                    }
                }
            }

            public void Stroke(float x0, float y0, float x1, float y1, float thickness)
            {
                float ax = Px(x0), ay = Px(y0), bx = Px(x1), by = Px(y1), half = thickness * .5f;
                int minX = Mathf.FloorToInt(Mathf.Min(ax, bx) - half - 1), maxX = Mathf.CeilToInt(Mathf.Max(ax, bx) + half + 1);
                int minY = Mathf.FloorToInt(Mathf.Min(ay, by) - half - 1), maxY = Mathf.CeilToInt(Mathf.Max(ay, by) + half + 1);
                float dx = bx - ax, dy = by - ay;
                float len2 = dx * dx + dy * dy;
                for (int py = minY; py <= maxY; py++)
                {
                    for (int px = minX; px <= maxX; px++)
                    {
                        float t = len2 > 0.0001f ? Mathf.Clamp01(((px + .5f - ax) * dx + (py + .5f - ay) * dy) / len2) : 0f;
                        float qx = ax + dx * t, qy = ay + dy * t;
                        float d = Mathf.Sqrt((px + .5f - qx) * (px + .5f - qx) + (py + .5f - qy) * (py + .5f - qy));
                        Plot(px, py, half + .5f - d);
                    }
                }
            }

            public void Ring(float cx, float cy, float r, float thickness, float from = 0f, float to = 6.2832f)
            {
                int steps = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(to - from) * 18f));
                float prevX = 0f, prevY = 0f;
                for (int i = 0; i <= steps; i++)
                {
                    float a = from + (to - from) * (i / (float)steps);
                    float x = cx + Mathf.Cos(a) * r, y = cy + Mathf.Sin(a) * r;
                    if (i > 0) Stroke(prevX, prevY, x, y, thickness);
                    prevX = x; prevY = y;
                }
            }

            public void Rect(float x0, float y0, float x1, float y1, float thickness)
            {
                Stroke(x0, y0, x1, y0, thickness);
                Stroke(x1, y0, x1, y1, thickness);
                Stroke(x1, y1, x0, y1, thickness);
                Stroke(x0, y1, x0, y0, thickness);
            }

            public void FillRect(float x0, float y0, float x1, float y1)
            {
                int ax = Mathf.FloorToInt(Px(Mathf.Min(x0, x1))), bx = Mathf.CeilToInt(Px(Mathf.Max(x0, x1)));
                int ay = Mathf.FloorToInt(Px(Mathf.Min(y0, y1))), by = Mathf.CeilToInt(Px(Mathf.Max(y0, y1)));
                for (int y = ay; y < by; y++)
                {
                    for (int x = ax; x < bx; x++) Plot(x, y, 1f);
                }
            }

            public void Poly(params float[] xy)
            {
                int n = xy.Length / 2;
                var xs = new float[xy.Length / 2];
                var ys = new float[xy.Length / 2];
                for (int i = 0; i < n; i++)
                {
                    xs[i] = Px(xy[i * 2]);
                    ys[i] = Px(xy[i * 2 + 1]);
                }
                float minX = xs[0], maxX = xs[0], minY = ys[0], maxY = ys[0];
                for (int i = 1; i < n; i++)
                {
                    minX = Mathf.Min(minX, xs[i]); maxX = Mathf.Max(maxX, xs[i]);
                    minY = Mathf.Min(minY, ys[i]); maxY = Mathf.Max(maxY, ys[i]);
                }
                for (int py = Mathf.FloorToInt(minY); py <= Mathf.CeilToInt(maxY); py++)
                {
                    for (int px = Mathf.FloorToInt(minX); px <= Mathf.CeilToInt(maxX); px++)
                    {
                        float hits = 0f;
                        for (int sy = 0; sy < 2; sy++)
                        {
                            for (int sx = 0; sx < 2; sx++)
                            {
                                float x = px + .25f + sx * .5f, y = py + .25f + sy * .5f;
                                if (Inside(xs, ys, n, x, y)) hits += 1f;
                            }
                        }
                        if (hits > 0f) Plot(px, py, hits / 4f);
                    }
                }
            }

            static bool Inside(float[] xs, float[] ys, int n, float x, float y)
            {
                bool inside = false;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    if ((ys[i] > y) != (ys[j] > y) &&
                        x < (xs[j] - xs[i]) * (y - ys[i]) / (ys[j] - ys[i] + 0.000001f) + xs[i])
                        inside = !inside;
                }
                return inside;
            }

            public Texture2D Build(string name)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.name = name;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var px = new Color32[size * size];
                for (int i = 0; i < px.Length; i++)
                {
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(cov[i]) * 255f);
                    px[i] = new Color32(255, 255, 255, a);
                }
                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
        }
    }
}
