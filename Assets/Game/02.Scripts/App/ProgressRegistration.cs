using VContainer;

// 전투 선택은 프로필 미리보기만 읽는다. 실제 저장을 여는 Load 콜백은 Main에만 둔다.
internal static class ProgressRegistration
{
    public static void Register(IContainerBuilder builder)
    {
        builder.Register<ResourceService>(Lifetime.Scoped);
        builder.Register(resolver => resolver.Resolve<ResourceService>().LoadJson<RunRulesData>("Data/Run/run_rules"), Lifetime.Scoped);
        builder.Register<CharacterRepository>(Lifetime.Scoped);
        builder.Register<ItemRepository>(Lifetime.Scoped);
        builder.Register<GradeRepository>(Lifetime.Scoped);
        builder.Register<BagRulesRepository>(Lifetime.Scoped);
        builder.Register<ProgressModel>(Lifetime.Scoped);
        builder.Register<ISaveFileSystem, SaveFileSystem>(Lifetime.Scoped);
        builder.Register(r => new SaveService(r.Resolve<ISaveFileSystem>(), LabProfile.Directory(SaveService.DefaultDirectory(), LabProfile.Active, LabProfile.Rules)), Lifetime.Scoped);
        builder.Register<HeroLevelRepository>(Lifetime.Scoped);
        builder.Register(r => r.Resolve<HeroLevelRepository>().Rules, Lifetime.Scoped);
        builder.Register<ProgressService>(Lifetime.Scoped);
    }
}
