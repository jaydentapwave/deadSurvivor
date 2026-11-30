public class StageRepository
{
    private readonly ResourceService _resources;

    public StageRepository(ResourceService resources) => _resources = resources;

    public virtual bool Has(string id) => _resources.HasJson($"Data/Stage/{id}");

    public virtual StageData Get(string id) => _resources.LoadJson<StageData>($"Data/Stage/{id}");
}
