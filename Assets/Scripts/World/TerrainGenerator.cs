using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace LestingCraft.World
{
    // Pure integer hash + smooth value noise. One natural world: biomes, relief,
    // caves, water and vegetation only — no planets, dimensions, story sites or
    // authored structures (removed in the foundation cleanup). Generation
    // version 1 hash/noise and the Lestingia height field are unchanged.
    public static class TerrainGenerator
    {
        public const int Version = 2;
        public static uint Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed ^ (uint)x * 374761393u ^ (uint)y * 668265263u ^ (uint)z * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }
        private static float Unit(int x, int y, int z, int seed) => (Hash(x, y, z, seed) & 65535u) / 65535f;
        public static float Noise(float x, float z, int seed)
        {
            int ix = (int)math.floor(x), iz = (int)math.floor(z);
            float tx = x - ix, tz = z - iz;
            tx = tx * tx * (3 - 2 * tx); tz = tz * tz * (3 - 2 * tz);
            return math.lerp(math.lerp(Unit(ix, 0, iz, seed), Unit(ix + 1, 0, iz, seed), tx),
                math.lerp(Unit(ix, 0, iz + 1, seed), Unit(ix + 1, 0, iz + 1, seed), tx), tz);
        }
        // Realistic heightfield (generation 4): domain-warped fBm continents, ridged
        // mountain ranges, carved river channels with elevated water levels and inland
        // lake basins, plus a guaranteed spawn meadow at the origin. Mirrors
        // Server/src/terrain-legacy.js operation for operation (float32 everywhere);
        // the server validates fauna against the same heights and water levels.
        struct GenFields { public float Wx, Wz, C, M, T, E; }

        static float Smooth(float a, float b, float x)
        {
            float t = x < a ? 0f : x > b ? 1f : (x - a) / (b - a);
            return t * t * (3 - 2 * t);
        }

        static float Fbm(float x, float z, int seed, int octaves)
        {
            float sum = 0f, amp = .5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Noise(x, z, seed + i * 7919);
                norm += amp;
                x *= 2.03f; z *= 2.03f; amp *= .5f;
            }
            return sum / norm;
        }

        static GenFields Fields(int x, int z, int seed)
        {
            float wx = x + (Noise(x / 170f, z / 170f, seed ^ 7771) - .5f) * 120f;
            float wz = z + (Noise(x / 170f, z / 170f, seed ^ 7787) - .5f) * 120f;
            float c = Fbm(wx / 230f, wz / 230f, seed ^ 101, 4);
            float m = Smooth(.56f, .74f, Fbm(wx / 280f, wz / 280f, seed ^ 404, 3));
            float d = 1f - math.abs(2f * Noise(wx / 120f + 31.7f, wz / 120f + 11.3f, seed ^ 808) - 1f);
            float chan = Smooth(.86f, .995f, d);
            float elev = Smooth(.52f, .78f, Fbm(wx / 260f, wz / 260f, seed ^ 111, 2)) * 44f * (.3f + .7f * m);
            return new GenFields { Wx = wx, Wz = wz, C = c, M = m, T = chan, E = elev };
        }

        static float LakeDepth(int x, int z, int seed)
        {
            int cx = (int)math.floor(x / 224f), cz = (int)math.floor(z / 224f);
            float best = 0f;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int a = cx + dx, b = cz + dz;
                    uint h = Hash(a, 0, b, seed ^ 6060);
                    if (h % 3 != 0) continue;
                    int lx = a * 224 + 40 + (int)(h % 144), lz = b * 224 + 40 + (int)((h >> 8) % 144);
                    int rad = 30 + (int)((h >> 16) % 26), dep = 4 + (int)((h >> 24) % 5);
                    int ddx = x - lx, ddz = z - lz;
                    float dist = (float)math.sqrt((float)(ddx * ddx + ddz * ddz));
                    float tt = Smooth(0f, 1f, 1f - dist / rad);
                    float v = dep * (tt * tt);
                    if (v > best) best = v;
                }
            return best;
        }

        /// <summary>Surface water level at a column: sea/river/lake level, always an integer.</summary>
        public static int WaterLevel(int x, int z, int seed)
        {
            var F = Fields(x, z, seed);
            return 40 + (int)(F.E * F.T + .5f);
        }

        public static int Height(int x, int z, int seed)
        {
            var F = Fields(x, z, seed);
            float h = 30f + F.C * 32f;
            h += (Fbm(F.Wx / 41f, F.Wz / 41f, seed ^ 202, 3) - .5f) * 10f;
            h += (Noise(x / 9f, z / 9f, seed ^ 303) - .5f) * 2.5f;
            float r1 = 1f - math.abs(2f * Noise(F.Wx / 105f, F.Wz / 105f, seed ^ 505) - 1f);
            float r2 = 1f - math.abs(2f * Noise(F.Wx / 38f, F.Wz / 38f, seed ^ 606) - 1f);
            float ridge = r1 * .72f + r2 * .28f;
            ridge = (ridge * ridge) * (ridge * ridge);
            h += ridge * 88f * F.M * Smooth(.42f, .58f, F.C);
            h -= LakeDepth(x, z, seed);
            float sd = (float)math.sqrt((float)(x * x + z * z));
            float st = 1f - Smooth(45f, 150f, sd);
            h += (48f - h) * st;
            if (F.T > 0f)
            {
                float bed = 40f + F.E * F.T - 2f;
                h += (math.min(h, bed) - h) * F.T;
            }
            if (h < 6f) h = 6f; else if (h > 150f) h = 150f;
            return (int)h;
        }

        /// <summary>Highest water surface touching this column from any side (own level included).</summary>
        public static int FallCeiling(int x, int z, int seed, int wl)
        {
            int best = wl;
            int n = WaterLevel(x + 1, z, seed); if (n > best) best = n;
            n = WaterLevel(x - 1, z, seed); if (n > best) best = n;
            n = WaterLevel(x, z + 1, seed); if (n > best) best = n;
            n = WaterLevel(x, z - 1, seed); if (n > best) best = n;
            return best;
        }

        /// <summary>True when this air cell is a falling sheet between river terraces:
        /// a neighbour column's higher water surface reaches this height.</summary>
        public static bool FallsAt(int x, int y, int z, int seed, int wl)
        {
            if (y > wl + 30) return false;
            return (Height(x + 1, z, seed) < y && WaterLevel(x + 1, z, seed) >= y)
                || (Height(x - 1, z, seed) < y && WaterLevel(x - 1, z, seed) >= y)
                || (Height(x, z + 1, seed) < y && WaterLevel(x, z + 1, seed) >= y)
                || (Height(x, z - 1, seed) < y && WaterLevel(x, z - 1, seed) >= y);
        }

        /// <summary>True when a horizontal neighbour drops at least 3 blocks below h (cliff faces).</summary>
        public static bool Steep(int x, int z, int h, int seed)
        {
            return h - Height(x + 1, z, seed) >= 3 || h - Height(x - 1, z, seed) >= 3
                || h - Height(x, z + 1, seed) >= 3 || h - Height(x, z - 1, seed) >= 3;
        }

        public static ushort Sample(int x, int y, int z, int seed)
        {
            if (y < 0 || y >= ChunkData.SizeY) return BlockRegistry.AirId;
            return SampleColumn(x, y, z, seed, Height(x, z, seed));
        }

        public static ushort SampleColumn(int x, int y, int z, int seed, int height)
        {
            if (y < 0) return BlockRegistry.AirId;
            if (y == 0) return BlockRegistry.BedrockId;
            if (y > height)
            {
                if (y <= 40) return BlockRegistry.WaterId;
                if (y <= height + 8 && height > 41 && height < 62)
                    return Tree(x, y, z, seed);
                return BlockRegistry.AirId;
            }
            if (y > 4 && y < height - 4)
            {
                float cave = Noise(x / 9f + y * .12f, z / 9f - y * .09f, seed ^ 910);
                if (cave > .81f) return BlockRegistry.AirId;
            }
            if (y == height) return height <= 41 ? BlockRegistry.SandId : height >= 92 ? BlockRegistry.SnowId : BlockRegistry.GrassId;
            if (y > height - 4) return BlockRegistry.DirtId;
            return Hash(x, y, z, seed) % 143 == 0 ? BlockRegistry.OreId : BlockRegistry.StoneId;
        }

        // Ore-lode and stone-band variants for the deep subsurface (content v2 look).
        public static ushort Expanded(ushort original, int x, int y, int z, int seed, int height)
        {
            uint region = Hash((int)math.floor(x / 8f), (int)math.floor(y / 6f), (int)math.floor(z / 8f), seed ^ 41011);
            if (original == 2) { if (height <= 44 && y >= height - 2) return region % 2 == 0 ? (ushort)33 : (ushort)34; return original; }
            if (original == 6 && region % 4 == 0) return 32;
            if (original != 1 && original != 13) return original;
            uint lode = Hash((int)math.floor(x / 3f), (int)math.floor(y / 3f), (int)math.floor(z / 3f), seed ^ 17711);
            if (original == 13 || lode % 47 == 0)
            {
                int roll = (int)((lode >> 9) % 100); if (roll < 27) return 19; if (roll < 51) return 20; if (roll < 69) return 21;
                if (roll < 76 && y < 24) return 22; if (roll < 83 && y < 34) return 23; if (roll < 92) return 24; return 25;
            }
            if (y < height - 5) { switch (region % 8) { case 0: case 1: return 27; case 2: case 3: return 28; case 4: return 29; case 5: if (y < 28) return 30; break; } }
            return original;
        }

        /// <summary>Full natural sampler: biome surface, caves, trees and ore lodes.</summary>
        public static ushort SampleContent(int x, int y, int z, int seed)
        {
            return BiomeGenerator.Sample(x, y, z, seed);
        }

        private static ushort Tree(int x, int y, int z, int seed)
        {
            int cellX = (int)math.floor(x / 8f), cellZ = (int)math.floor(z / 8f);
            for (int cx = cellX - 1; cx <= cellX + 1; cx++)
                for (int cz = cellZ - 1; cz <= cellZ + 1; cz++)
                {
                    uint hash = Hash(cx, 0, cz, seed ^ 500);
                    if (hash % 4 != 0) continue;
                    int ax = cx * 8 + 2 + (int)(hash % 4), az = cz * 8 + 2 + (int)((hash >> 4) % 4);
                    int h = Height(ax, az, seed);
                    if (h <= 41 || h >= 62) continue;
                    int dy = y - h, dx = math.abs(x - ax), dz = math.abs(z - az);
                    if (dx == 0 && dz == 0 && dy >= 1 && dy <= 5) return BlockRegistry.WoodId;
                    if (dy >= 4 && dy <= 7 && dx <= 2 && dz <= 2 && dx + dz < 4) return BlockRegistry.LeavesId;
                }
            return BlockRegistry.AirId;
        }
    }

    [BurstCompile]
    public struct GenerateChunkJob : IJobParallelFor
    {
        public int OriginX, OriginZ, Seed;
        [NativeDisableParallelForRestriction] public NativeArray<ushort> Blocks;
        public void Execute(int column)
        {
            int x = column % ChunkData.SizeX, z = column / ChunkData.SizeX;
            int wx = OriginX + x, wz = OriginZ + z;
            int h = TerrainGenerator.Height(wx, wz, Seed);
            var trees = BiomeGenerator.Trees(wx, wz, Seed, h);
            var biome = BiomeGenerator.At(wx, wz, Seed);
            int wl = TerrainGenerator.WaterLevel(wx, wz, Seed);
            int fallCeil = TerrainGenerator.FallCeiling(wx, wz, Seed, wl);
            for (int y = 0; y < ChunkData.SizeY; y++)
                Blocks[ChunkData.IndexOf(x, y, z)] = BiomeGenerator.Column(wx, y, wz, Seed, h, trees, biome, wl, fallCeil);
        }
    }
}
