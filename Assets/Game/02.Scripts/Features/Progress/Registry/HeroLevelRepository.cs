public sealed class HeroLevelRepository
{
    public HeroLevelData Rules { get; }

    public HeroLevelRepository(ResourceService resources)
    {
        Rules = resources.LoadJson<HeroLevelData>("Data/Progress/hero_levels");
    }
}
