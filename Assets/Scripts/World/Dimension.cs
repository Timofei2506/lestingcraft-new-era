namespace LestingCraft.World
{
    /// <summary>
    /// The single playable world of the foundation build. All planetary bodies,
    /// frontier realms and secondary dimensions were removed in the
    /// foundation-cleanup rework; the enum name is kept so existing save/network
    /// plumbing keeps a stable world identifier (always <see cref="Lestingia"/>).
    /// </summary>
    public enum Dimension
    {
        Lestingia = 0
    }
}
