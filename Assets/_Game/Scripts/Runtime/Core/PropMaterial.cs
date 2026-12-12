namespace Game.Core
{
    /// <summary>What a prop is made of: decides how hard a hit must be to break it and how it reacts (honest-stacks spec §2–3).</summary>
    public enum PropMaterial
    {
        Ceramic,
        Glass,
        SoftFood,
        FirmFood,
        Paper,
        Toy,
        Wood,
        Metal,
    }
}
