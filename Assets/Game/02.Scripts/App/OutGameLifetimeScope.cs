using UnityEngine;
using VContainer;
using VContainer.Unity;

public sealed class OutGameLifetimeScope : LifetimeScope
{
    [SerializeField] private RectTransform panel;

#if UNITY_EDITOR
    protected override void Awake()
    {
        LabProfile.StartInOutGame = false;
        base.Awake();
    }
#endif

    protected override void Configure(IContainerBuilder builder)
    {
        ProgressRegistration.Register(builder);
        builder.RegisterInstance(panel);
        builder.RegisterEntryPoint<OutGamePresenter>(Lifetime.Scoped).AsSelf();
    }
}
