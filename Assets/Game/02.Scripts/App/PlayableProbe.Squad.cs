#if UNITY_EDITOR
using System.Linq;

public static partial class PlayableProbe
{
    private static UI_SquadView SquadView => Resolve<UI_SquadView>();
    private static int SquadIndex(string id) => Resolve<SquadService>().Order.ToList().IndexOf(id);
    public static string SquadSelectedIds => string.Join(",", Resolve<SquadModel>().Selected.CurrentValue);
    public static int SquadCardCount => SquadView.Cards.Count(card => card.isActiveAndEnabled);
    public static void TapSquadCard(string id) => Click(SquadView.Cards[SquadIndex(id)].Button);
    public static bool IsSquadBagBenched(string id) => SquadView.IsBenched(SquadIndex(id));
    public static string SquadStatusText => SquadView.StatusText;
    public static bool CanPressSquadDepart => SquadView.Depart.isActiveAndEnabled && SquadView.Depart.IsInteractable();
    public static void PressSquadDepart() => Click(SquadView.Depart);
    public static void PressSquadToMap() => Click(SquadView.Back);
    public static string SquadStageLabel => SquadView.StageLabel;
    public static string SquadEnemiesText => SquadView.EnemiesText;
    public static string StageMapEnemiesText => StageMapView.EnemiesText;
    public static int MemberCount => Resolve<PartyModel>().MemberList.Count;
    public static int VisibleMemberCardCount => Resolve<UI_BattleHudView>().MemberStatusViews.Count(card => card.isActiveAndEnabled);
    public static bool IsSquadInsideSafeArea => InsideSafeArea(SquadView.Elements);
    public static bool SquadElementsOverlap
    {
        get
        {
            var rects = SquadView.Elements.Select(ScreenRect).ToArray();
            return rects.SelectMany((r,i) => rects.Skip(i+1).Select(r.Overlaps)).Any(hit => hit);
        }
    }
    public static string ActiveScreenRoots => string.Join(",", Resolve<ScreenPresenter>().ScreenRoots
        .Where(pair => pair.Value.activeInHierarchy).Select(pair => pair.Key));
}
#endif
