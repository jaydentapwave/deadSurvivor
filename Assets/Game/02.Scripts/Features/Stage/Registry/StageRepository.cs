public class StageRepository
{
    private readonly ResourceService _resources;

    public StageRepository(ResourceService resources) => _resources = resources;

    public virtual bool Has(string id) => _resources.HasJson($"Data/Stage/{id}");

    public virtual StageData Get(string id)
    {
        var stage = _resources.LoadJson<StageData>($"Data/Stage/{id}");
        if (LabProfile.Active == LabMode.Main)
        {
            return stage;
        }

        var rules = _resources.LoadJson<LabRules>("Data/Lab/classless_rules");
        if (id != rules.stageId)
        {
            return stage;
        }

        // 원정의 맵 미리보기와 실제 전투가 같은 웨이브를 읽는다.
        foreach (var battle in rules.battles)
        {
            var zone = System.Array.Find(stage.zones, z => z.id == battle.id);
            zone.waveGapSeconds = battle.waveGapSeconds;
            zone.entryInterval = battle.entryInterval;
            zone.waves = battle.waves;
        }
        return stage;
    }
}
