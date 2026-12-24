using VContainer.Unity;

public sealed class StageDepartStarter : IStartable
{
    private readonly RunService _run;
    private readonly RunSettingsModel _settings;

    public StageDepartStarter(RunService run, RunSettingsModel settings)
    {
        _run = run;
        _settings = settings;
    }

    public void Start()
    {
        if (StageSelection.ConsumeDepartOnLoad())
            _run.DepartWithChoices(_settings.Seed, _settings.EnemyCountScale);
    }
}
