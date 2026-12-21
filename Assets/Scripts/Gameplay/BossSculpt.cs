using System;
using System.Collections.Generic;
using LestingCraft.World;

namespace LestingCraft.Gameplay
{
    /// <summary>One palette entry of a voxel sculpt: a real PBR layer name plus tint and emission.</summary>
    public struct SculptPal
    {
        public string Name;
        public string Layer;
        public float R, G, B;
        public float Emission;
        public SculptPal(string name, string layer, float r, float g, float b, float emission)
        { Name = name; Layer = layer; R = r; G = g; B = b; Emission = emission; }
    }

    /// <summary>One articulated part: its pivot in model metres and its owned cells (x,y,z,palette).</summary>
    public struct SculptPartData
    {
        public string Name;
        public float PX, PY, PZ;
        public int[] Cells;
    }

    /// <summary>Complete deterministic sculpt: palette, articulated parts and one optional local light.</summary>
    public sealed class SculptData
    {
        public string Name;
        public float Unit;
        public SculptPal[] Palette;
        public SculptPartData[] Parts;
        public float LightX, LightY, LightZ, LightR, LightG, LightB, LightRange, LightIntensity;
        public int CellCount;
        public float MinX, MinY, MinZ, MaxX, MaxY, MaxZ;
        public float Height { get { return MaxY - MinY; } }
        public float Width { get { return MaxX - MinX; } }
        public float Depth { get { return MaxZ - MinZ; } }
        public bool HasPart(string name)
        {
            if (Parts == null) return false;
            for (int i = 0; i < Parts.Length; i++)
                if (Parts[i].Name == name) return true;
            return false;
        }
    }

    /// <summary>
    /// Authoring-time voxel sculpt builder. Pure C# (no Unity types) so the same geometry is
    /// compiled by the game, the mono headless checks and the offline JSON exporter.
    /// </summary>
    public sealed class Sculptor
    {
        readonly float unit;
        readonly List<SculptPal> palette = new List<SculptPal>();
        readonly List<string> partOrder = new List<string>();
        readonly Dictionary<string, float[]> pivots = new Dictionary<string, float[]>();
        readonly Dictionary<string, Dictionary<long, int>> maps = new Dictionary<string, Dictionary<long, int>>();
        string current = "body";
        readonly Random rng;

        public Sculptor(float unit, int seed)
        {
            this.unit = unit;
            rng = new Random(seed & 0x7fffffff);
            Part("body", 0, 0, 0);
        }

        public float Unit { get { return unit; } }
        public int Seed { get { return rng.Next(); } }

        public int Pal(string name, string layer, float r, float g, float b, float emission)
        {
            for (int i = 0; i < palette.Count; i++)
                if (palette[i].Name == name) return i;
            palette.Add(new SculptPal(name, layer, r, g, b, emission));
            return palette.Count - 1;
        }

        public void Part(string name, float px, float py, float pz)
        {
            current = name;
            if (!maps.ContainsKey(name))
            {
                maps[name] = new Dictionary<long, int>();
                partOrder.Add(name);
                pivots[name] = new[] { px, py, pz };
            }
        }

        static long Key(int x, int y, int z)
        {
            return ((long)(uint)(x + 1024) << 40) | ((long)(uint)(y + 1024) << 20) | (uint)(z + 1024);
        }

        void Put(int x, int y, int z, int mat)
        {
            maps[current][Key(x, y, z)] = mat;
        }

        public void Ellipsoid(float cx, float cy, float cz, float rx, float ry, float rz, int mat, float bevel = 1.16f)
        {
            if (rx <= 0 || ry <= 0 || rz <= 0) return;
            int x0 = (int)Math.Floor((cx - rx) / unit), x1 = (int)Math.Ceiling((cx + rx) / unit);
            int y0 = (int)Math.Floor((cy - ry) / unit), y1 = (int)Math.Ceiling((cy + ry) / unit);
            int z0 = (int)Math.Floor((cz - rz) / unit), z1 = (int)Math.Ceiling((cz + rz) / unit);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    for (int z = z0; z <= z1; z++)
                    {
                        float dx = ((x + .5f) * unit - cx) / rx, dy = ((y + .5f) * unit - cy) / ry, dz = ((z + .5f) * unit - cz) / rz;
                        float m = Math.Max(Math.Max(Math.Abs(dx), Math.Abs(dy)), Math.Abs(dz));
                        if (m <= 1 && dx * dx + dy * dy + dz * dz <= bevel) Put(x, y, z, mat);
                    }
        }

        public void Box(float cx, float cy, float cz, float hx, float hy, float hz, int mat)
        {
            int x0 = (int)Math.Floor((cx - hx) / unit), x1 = (int)Math.Floor((cx + hx) / unit);
            int y0 = (int)Math.Floor((cy - hy) / unit), y1 = (int)Math.Floor((cy + hy) / unit);
            int z0 = (int)Math.Floor((cz - hz) / unit), z1 = (int)Math.Floor((cz + hz) / unit);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    for (int z = z0; z <= z1; z++)
                        Put(x, y, z, mat);
        }

        public void Shell(float cx, float cy, float cz, float rx, float ry, float rz, float thick, int mat)
        {
            if (rx <= 0 || ry <= 0 || rz <= 0) return;
            int x0 = (int)Math.Floor((cx - rx) / unit), x1 = (int)Math.Ceiling((cx + rx) / unit);
            int y0 = (int)Math.Floor((cy - ry) / unit), y1 = (int)Math.Ceiling((cy + ry) / unit);
            int z0 = (int)Math.Floor((cz - rz) / unit), z1 = (int)Math.Ceiling((cz + rz) / unit);
            float ix = rx - thick, iy = ry - thick, iz = rz - thick;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    for (int z = z0; z <= z1; z++)
                    {
                        float dx = ((x + .5f) * unit - cx) / rx, dy = ((y + .5f) * unit - cy) / ry, dz = ((z + .5f) * unit - cz) / rz;
                        float m = Math.Max(Math.Max(Math.Abs(dx), Math.Abs(dy)), Math.Abs(dz));
                        if (m > 1 || dx * dx + dy * dy + dz * dz > 1.16f) continue;
                        if (ix > 0 && iy > 0 && iz > 0)
                        {
                            float ex = ((x + .5f) * unit - cx) / ix, ey = ((y + .5f) * unit - cy) / iy, ez = ((z + .5f) * unit - cz) / iz;
                            if (ex * ex + ey * ey + ez * ez < 1.0f) continue;
                        }
                        Put(x, y, z, mat);
                    }
        }

        /// <summary>Tapered capsule segment between two 3D points — crisp limbs, horns, ribs and spines.</summary>
        public void Tube(float x0, float y0, float z0, float x1, float y1, float z1, float r0, float r1, int mat)
        {
            float dx = x1 - x0, dy = y1 - y0, dz = z1 - z0;
            float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            int steps = Math.Max(2, (int)Math.Ceiling(len / (unit * .42f)));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float r = r0 + (r1 - r0) * t;
                Ellipsoid(x0 + dx * t, y0 + dy * t, z0 + dz * t, r, r, r, mat);
            }
        }

        /// <summary>Catmull-Rom limb sampled into bevelled cubes; radii interpolate per control point.</summary>
        public void Path(float[] pts, float[] radii, int mat)
        {
            int n = pts.Length / 3;
            if (n < 2) return;
            for (int i = 0; i < n - 1; i++)
            {
                float[] p0 = At(pts, i - 1, n), p1 = At(pts, i, n), p2 = At(pts, i + 1, n), p3 = At(pts, i + 2, n);
                float len = Dist(p1, p2);
                int steps = Math.Max(2, (int)Math.Ceiling(len / (unit * .38f))) + 1;
                for (int j = 0; j <= steps; j++)
                {
                    float t = j / (float)steps, t2 = t * t, t3 = t2 * t;
                    float cx = .5f * (2 * p1[0] + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3);
                    float cy = .5f * (2 * p1[1] + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3);
                    float cz = .5f * (2 * p1[2] + (-p0[2] + p2[2]) * t + (2 * p0[2] - 5 * p1[2] + 4 * p2[2] - p3[2]) * t2 + (-p0[2] + 3 * p1[2] - 3 * p2[2] + p3[2]) * t3);
                    float r = radii[i] * (1 - t) + radii[i + 1] * t;
                    Ellipsoid(cx, cy, cz, r, r, r, mat);
                }
            }
        }

        static float[] At(float[] pts, int i, int n)
        {
            int k = i < 0 ? 0 : i >= n ? n - 1 : i;
            return new[] { pts[k * 3], pts[k * 3 + 1], pts[k * 3 + 2] };
        }

        static float Dist(float[] a, float[] b)
        {
            float dx = a[0] - b[0], dy = a[1] - b[1], dz = a[2] - b[2];
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public void Ring(float cx, float cy, float cz, float radius, float tube, int mat)
        {
            int steps = Math.Max(16, (int)(radius / unit * 2.2f));
            for (int i = 0; i < steps; i++)
            {
                double a = i * Math.PI * 2 / steps;
                Ellipsoid(cx + (float)Math.Cos(a) * radius, cy, cz + (float)Math.Sin(a) * radius, tube, tube, tube, mat);
            }
        }

        public void RingVertical(float cx, float cy, float cz, float radius, float tube, int mat)
        {
            int steps = Math.Max(16, (int)(radius / unit * 2.2f));
            for (int i = 0; i < steps; i++)
            {
                double a = i * Math.PI * 2 / steps;
                Ellipsoid(cx + (float)Math.Cos(a) * radius, cy + (float)Math.Sin(a) * radius, cz, tube, tube, tube, mat);
            }
        }

        public void Cracks(int mat, int count, int length, float y0, float y1)
        {
            var keys = new List<long>(maps[current].Keys);
            if (keys.Count == 0) return;
            int placed = 0, attempts = 0;
            while (placed < count && attempts < count * 14 + 8)
            {
                attempts++;
                long start = keys[rng.Next(keys.Count)];
                int x = (int)((start >> 40) & 0xfffff) - 1024;
                int y = (int)((start >> 20) & 0xfffff) - 1024;
                int z = (int)(start & 0xfffff) - 1024;
                float fy = y * unit;
                if (fy < y0 || fy > y1) continue;
                placed++;
                int dx = rng.Next(3) - 1, dz = rng.Next(3) - 1;
                if (dx == 0 && dz == 0) dx = 1;
                for (int s = 0; s < length; s++)
                {
                    if (rng.Next(10) < 3) dx = -dx;
                    if (rng.Next(10) < 3) dz = -dz;
                    int dy = rng.Next(3) - 1;
                    x += dx; y += dy; z += dz;
                    long k = Key(x, y, z);
                    if (maps[current].ContainsKey(k)) maps[current][k] = mat;
                    else
                    {
                        long inner = Key(x - dx, y, z - dz);
                        if (maps[current].ContainsKey(inner)) maps[current][inner] = mat;
                    }
                }
            }
        }

        public void Eyes(float hx, float hy, float hz, float sep, float r, int sclera, int iris, int pupil)
        {
            int glint = Pal("eye glint", "glow-shroom", 1f, .97f, .88f, 2.6f);
            for (int side = -1; side <= 1; side += 2)
            {
                Ellipsoid(side * sep, hy, hz - r * .38f, r * 1.12f, r * .82f, r * .52f, pupil);
                Ellipsoid(side * sep + hx * 0, hy, hz, r, r, r * .7f, sclera);
                Ellipsoid(side * sep, hy, hz + r * .55f, r * .62f, r * .62f, r * .5f, iris);
                Ellipsoid(side * sep, hy, hz + r * .95f, r * .28f, r * .28f, r * .3f, pupil);
                Ellipsoid(side * sep + r * .30f, hy + r * .32f, hz + r * .70f, r * .15f, r * .15f, r * .11f, glint);
            }
        }

        public int Rng(int max) { return rng.Next(max); }

        public SculptData Finish(string name)
        {
            var parts = new SculptPartData[partOrder.Count];
            int total = 0;
            float minX = 1e9f, minY = 1e9f, minZ = 1e9f, maxX = -1e9f, maxY = -1e9f, maxZ = -1e9f;
            for (int i = 0; i < partOrder.Count; i++)
            {
                string pn = partOrder[i];
                var map = maps[pn];
                var cells = new int[map.Count * 4];
                int k = 0;
                foreach (var pair in map)
                {
                    int x = (int)((pair.Key >> 40) & 0xfffff) - 1024;
                    int y = (int)((pair.Key >> 20) & 0xfffff) - 1024;
                    int z = (int)(pair.Key & 0xfffff) - 1024;
                    cells[k++] = x; cells[k++] = y; cells[k++] = z; cells[k++] = pair.Value;
                    float wx = x * unit, wy = y * unit, wz = z * unit;
                    if (wx < minX) minX = wx; if (wx + unit > maxX) maxX = wx + unit;
                    if (wy < minY) minY = wy; if (wy + unit > maxY) maxY = wy + unit;
                    if (wz < minZ) minZ = wz; if (wz + unit > maxZ) maxZ = wz + unit;
                }
                total += map.Count;
                var piv = pivots[pn];
                parts[i] = new SculptPartData { Name = pn, PX = piv[0], PY = piv[1], PZ = piv[2], Cells = cells };
            }
            var data = new SculptData
            {
                Name = name,
                Unit = unit,
                Palette = palette.ToArray(),
                Parts = parts,
                CellCount = total,
                MinX = minX, MinY = minY, MinZ = minZ, MaxX = maxX, MaxY = maxY, MaxZ = maxZ
            };
            if (hasLight)
            {
                data.LightX = lightX; data.LightY = lightY; data.LightZ = lightZ;
                data.LightR = lightR; data.LightG = lightG; data.LightB = lightB;
                data.LightRange = lightRange; data.LightIntensity = lightIntensity;
            }
            return data;
        }

        public void Light(float x, float y, float z, float r, float g, float b, float range, float intensity)
        {
            lightX = x; lightY = y; lightZ = z; lightR = r; lightG = g; lightB = b; lightRange = range; lightIntensity = intensity;
            hasLight = true;
        }

        bool hasLight;
        float lightX, lightY, lightZ, lightR, lightG, lightB, lightRange, lightIntensity;
    }

    /// <summary>
    /// Fine-voxel organic and mechanical planetary guardians, extra bosses, drones and Backrooms stalker.
    /// Every world guardian has a distinct silhouette, layered PBR armour and emissive weak points.
    /// </summary>
    public static class BossSculpts
    {
        /// <summary>The single world's guardian sculpt (planetary guardians were removed).</summary>
        public static SculptData For(int seed) { return Warden(seed, false); }

        public static SculptData Extra(string name, int seed) { return Warden(seed, true); }

        static void DigitigradeLeg(Sculptor s, float side, float hipX, float hipY, float scale, int plate, int joint)
        {
            s.Path(new[] {
                side * hipX, hipY, 0f,
                side * (hipX + .26f * scale), hipY - .76f * scale, .32f * scale,
                side * (hipX + .32f * scale), hipY - 1.56f * scale, -.38f * scale,
                side * (hipX + .34f * scale), .28f * scale, .18f * scale,
                side * (hipX + .38f * scale), .14f * scale, .58f * scale },
                new[] { .32f * scale, .28f * scale, .22f * scale, .19f * scale, .24f * scale }, plate);
            s.Ellipsoid(side * (hipX + .26f * scale), hipY - .76f * scale, .32f * scale, .28f * scale, .28f * scale, .28f * scale, joint);
            s.Ellipsoid(side * (hipX + .32f * scale), hipY - 1.56f * scale, -.38f * scale, .22f * scale, .22f * scale, .22f * scale, joint);
        }

        static void RootLeg(Sculptor s, float side, int bark, int root)
        {
            s.Part(side < 0 ? "leg_l" : "leg_r", side * .52f, 2.25f, -.08f);
            for (int j = -1; j <= 1; j++)
            {
                s.Path(new[] {
                    side * .52f, 2.25f, -.08f,
                    side * (.70f + j * .12f), 1.52f, -.08f,
                    side * (.65f + j * .13f), .82f, .12f,
                    side * (.69f + j * .16f), .20f, .38f },
                    new[] { .22f, .24f, .21f, .16f }, j == 0 ? root : bark);
                s.Path(new[] {
                    side * (.69f + j * .16f), .22f, .32f,
                    side * (.72f + j * .20f), .12f, .65f,
                    side * (.79f + j * .22f), .10f, .96f - Math.Abs(j) * .11f },
                    new[] { .18f, .15f, .06f }, bark);
            }
        }

        static void ArchonRobe(Sculptor s, int cloth, int trim, float topY, float width)
        {
            s.Part("body", 0, 0, 0);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                float y = topY - t * 2.55f;
                float w = width * (1f - t * .68f);
                s.Ellipsoid(0, y, 0, w, .26f, w * .82f, i % 2 == 0 ? cloth : trim);
            }
            for (int k = 0; k < 8; k++)
            {
                double a = k * Math.PI * 2 / 8 + .35;
                float x = (float)Math.Cos(a) * width * .48f, z = (float)Math.Sin(a) * width * .44f;
                s.Path(new[] { x, topY - 2.35f, z, x * 1.15f, topY - 3.05f, z * 1.15f, x * .92f, topY - 3.65f, z * .92f },
                    new[] { .15f, .10f, .055f }, cloth);
            }
            s.Ring(0, topY + .28f, 0, width * .84f, .065f, trim);
        }

        // ---------- 1. Lestingia: Ancient Root Warden ----------

        public static SculptData Warden(int seed, bool variant)
        {
            var s = new Sculptor(.11f, seed);
            int bark = s.Pal("old outer bark", "bark", .76f, .67f, .54f, 0);
            int grain = s.Pal("inner root grain", "bark", .98f, .86f, .66f, 0);
            int carved = s.Pal("petrified carved wood", "mossy-stone", .94f, .86f, .68f, 0);
            int moss = s.Pal("moss in crevices", "mossy-stone", .56f, .82f, .44f, 0);
            int heart = s.Pal("amber living heart", "glow-shroom", 1f, .36f, .06f, 1.5f);
            int eye = s.Pal("ember eye", "glow-shroom", 1f, .68f, .18f, 2.2f);
            int pupil = s.Pal("hollow socket", "obsidian", .10f, .07f, .05f, 0);
            int charred = s.Pal("charred fissures", "bark", .32f, .27f, .22f, 0);

            for (int side = -1; side <= 1; side += 2) RootLeg(s, side, bark, grain);
            s.Part("body", 0, 0, 0);
            s.Path(new[] { -.55f, 2.12f, 0f, 0f, 2.27f, .05f, .55f, 2.12f, 0f }, new[] { .32f, .36f, .32f }, bark);
            s.Path(new[] { 0f, 2.10f, -.13f, -.06f, 2.85f, -.38f, .06f, 3.65f, -.38f, 0f, 4.30f, -.08f, 0f, 4.58f, 0f },
                new[] { .30f, .34f, .40f, .32f, .24f }, bark);

            for (int side = -1; side <= 1; side += 2)
            {
                s.Path(new[] { side * .44f, 2.15f, 0f, side * .86f, 2.68f, .14f, side * 1.04f, 3.42f, .02f, side * .90f, 3.98f, -.04f, side * .32f, 4.28f, 0f },
                    new[] { .26f, .32f, .38f, .42f, .24f }, bark);
                for (int j = 0; j < 3; j++)
                {
                    float y = 3.78f - j * .36f;
                    s.Path(new[] { side * .12f, y, -.34f, side * .70f, y + .06f, .10f, side * .84f, y - .04f, .48f, side * .52f, y - .26f, .78f },
                        new[] { .15f, .18f, .17f, .10f }, j == 1 ? grain : bark);
                }
                s.Part(side < 0 ? "arm_l" : "arm_r", side * .95f, 3.85f, -.02f);
                s.Ellipsoid(side * 1.02f, 4.02f, -.02f, .38f, .28f, .36f, moss);
                s.Path(new[] { side * .95f, 3.85f, -.02f, side * 1.28f, 3.25f, .06f, side * 1.48f, 2.52f, .16f, side * 1.54f, 1.82f, .32f },
                    new[] { .36f, .34f, .28f, .22f }, bark);
                for (int f = -1; f <= 1; f++)
                    s.Path(new[] { side * 1.54f, 1.82f, .32f, side * (1.60f + f * .07f), 1.44f, .50f + f * .11f, side * (1.62f + f * .09f), 1.16f, .68f + f * .16f },
                        new[] { .13f, .09f, .05f }, grain);
                s.Part("body", 0, 0, 0);
            }

            s.Ellipsoid(0, 3.58f, .28f, .32f, .36f, .26f, heart);
            s.Ellipsoid(0, 3.58f, .46f, .17f, .20f, .13f, eye);

            s.Part("head", 0, 4.58f, 0);
            s.Ellipsoid(0, 4.88f, .06f, .36f, .46f, .35f, carved);
            s.Ellipsoid(0, 4.62f, .30f, .22f, .24f, .18f, carved);
            s.Eyes(0, 4.94f, .35f, .16f, .10f, pupil, eye, pupil);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Path(new[] { side * .18f, 5.26f, 0f, side * .44f, 5.72f, -.08f, side * .72f, 6.12f, .06f, side * .94f, 6.42f, -.10f },
                    new[] { .13f, .10f, .075f, .045f }, bark);
                s.Path(new[] { side * .44f, 5.72f, -.08f, side * .56f, 6.02f, .24f }, new[] { .075f, .045f }, grain);
            }
            s.Part("body", 0, 0, 0);
            s.Cracks(charred, 28, 7, .4f, 4.4f);
            s.Cracks(moss, 22, 6, .4f, 4.1f);
            s.Light(0, 3.58f, .60f, 1f, .42f, .08f, 8f, 2.8f);
            return s.Finish(variant ? "Elder Root Warden" : "Ancient Guardian");
        }


        /// <summary>
        /// Sculpted 3D voxel Memorial Headstone &amp; Soul Lantern for player recoverable graves
        /// (replaces raw PrimitiveType.Cube in SurvivalSession).
        /// </summary>
        public static SculptData MemorialGrave(int seed = 0)
        {
            var s = new Sculptor(.045f, 3301 + Math.Abs(seed % 997));
            int granite = s.Pal("carved granite", "mossy-stone", .62f, .64f, .68f, 0);
            int moss = s.Pal("crevice moss", "mossy-stone", .42f, .66f, .38f, 0);
            int dark = s.Pal("iron bracket", "obsidian", .18f, .20f, .24f, 0);
            int gold = s.Pal("epitaph relief", "ore-gold", .90f, .76f, .34f, 0);
            int soul = s.Pal("soul lantern", "cherenkov-crystal", .52f, .82f, 1.00f, 2.2f);

            s.Part("body", 0, 0, 0);
            // Stepped stone plinth + mossy base
            s.Box(0, .06f, 0, .38f, .06f, .24f, granite);
            s.Box(0, .14f, 0, .32f, .05f, .19f, moss);
            // Upright arched headstone tablet
            s.Box(0, .52f, -.02f, .26f, .36f, .10f, granite);
            s.Ellipsoid(0, .86f, -.02f, .26f, .14f, .10f, granite);
            // Golden cross relief on front face
            s.Box(0, .62f, .085f, .04f, .22f, .025f, gold);
            s.Box(0, .68f, .085f, .13f, .04f, .025f, gold);
            // Wrought-iron lantern post & glowing azure soul lantern beside tablet
            s.Tube(.28f, .12f, .08f, .28f, .72f, .08f, .032f, .028f, dark);
            s.Tube(.28f, .72f, .08f, .18f, .72f, .08f, .026f, .026f, dark);
            s.Box(.18f, .58f, .08f, .065f, .085f, .065f, soul);
            s.Box(.18f, .67f, .08f, .08f, .025f, .08f, dark);

            return s.Finish("Memorial Grave");
        }
    }
}