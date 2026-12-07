public sealed class ShopRulesRepository
{
    private readonly ResourceService _resources;
    public ShopRulesRepository(ResourceService resources) => _resources = resources;
    public ShopRulesData Get(string id) => _resources.LoadJson<ShopRulesData>("Data/Shop/" + id);
}
