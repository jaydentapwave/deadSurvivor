public sealed class StageRepository
{
    private readonly ResourceService _resources;

    public StageRepository(ResourceService resources) => _resources = resources;

    public StageData Get(string id) => _resources.LoadJson<StageData>($"Data/Stage/{id}");
}
