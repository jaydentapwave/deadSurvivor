using System.Collections.Generic;
using System.Linq;

public class RegionRepository
{
    private readonly ResourceService _resources;

    public RegionRepository(ResourceService resources) => _resources = resources;

    public virtual IReadOnlyList<RegionData> RegionDataList => _resources.LoadAllJson<RegionData>("Data/Region").OrderBy(r => r.order).ToArray();

    public RegionData Get(string id) => _resources.LoadJson<RegionData>($"Data/Region/{id}");
}
