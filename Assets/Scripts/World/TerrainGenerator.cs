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
        public const int Version = 1;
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
        public static int Height(int x, int z, int seed)
        {
            float broad = Noise(x / 55f, z / 55f, seed), fine = Noise(x / 13f, z / 13f, seed ^ 731);
            return 30 + (int)(broad * 32 + fine * 9);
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
            if (y == height) return height <= 41 ? BlockRegistry.SandId : height >= 64 ? BlockRegistry.SnowId : BlockRegistry.GrassId;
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
            for (int y = 0; y < ChunkData.SizeY; y++)
                Blocks[ChunkData.IndexOf(x, y, z)] = BiomeGenerator.Column(wx, y, wz, Seed, h, trees, biome);
        }
    }
}
