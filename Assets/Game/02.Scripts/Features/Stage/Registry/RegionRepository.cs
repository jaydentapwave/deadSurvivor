public sealed class RegionRepository
{
    private readonly ResourceService _resources;

    public RegionRepository(ResourceService resources) => _resources = resources;

    public RegionData Get(string id) => _resources.LoadJson<RegionData>($"Data/Region/{id}");
}
