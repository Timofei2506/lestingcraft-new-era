namespace LestingCraft.Presentation
{
    public enum SurfaceSoundKind
    {
        Stone = 0,
        Grass = 1,
        Dirt = 2,
        Wood = 3,
        Snow = 4,
        Water = 5,
        Metal = 6
    }

    /// <summary>
    /// Footstep material for a block id. Pure and engine-free so the mapping can be verified
    /// headless - it is the only thing deciding what a player hears when they walk across
    /// the world's surfaces.
    /// </summary>
    public static class SurfaceSounds
    {
        public static SurfaceSoundKind Classify(ushort blockId)
        {
            switch (blockId)
            {
                case 7: case 8:
                    return SurfaceSoundKind.Water;
                case 3: case 5: case 44: case 23: case 24:
                    return SurfaceSoundKind.Grass;
                case 2: case 6: case 13: case 27: case 34:
                    return SurfaceSoundKind.Dirt;
                case 4: case 12: case 16: case 18:
                    return SurfaceSoundKind.Wood;
                case 14: case 32: case 33:
                    return SurfaceSoundKind.Snow;

                default:
                    if (blockId >= 54 && blockId <= 69) return SurfaceSoundKind.Metal;
                    return SurfaceSoundKind.Stone;
            }
        }
    }
}
