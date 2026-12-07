#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static partial class PlayableProbe
{
    private static UI_TestCheatView CheatView => Resolve<UI_LobbyView>().GetComponentInChildren<UI_TestCheatView>();

    private static void RequireCheatTempSave()
    {
        if (!IsTempSave)
        {
            throw new InvalidOperationException("판정용 임시 저장 폴더가 필요합니다");
        }
    }

    public static void PressTestCheatToggle()
    {
        RequireCheatTempSave();
        Click(CheatView.Toggle);
    }

    public static void PressTestCheat(string kind)
    {
        RequireCheatTempSave();
        Click(CheatView.Actions[kind]);
    }

    public static bool IsTestCheatInsideSafeArea => InsideSafeArea(new[] { (RectTransform)CheatView.Toggle.transform, CheatView.Panel });
    public static bool TestCheatOverlapsLobby
    {
        get
        {
            var lobby = Resolve<UI_LobbyView>();
            var toggle = ScreenRect((RectTransform)CheatView.Toggle.transform);
            return lobby.GetComponentsInChildren<UI_CharacterCardView>().Select(card => card.transform)
                .Append(lobby.ToMapButton.transform).Any(t => toggle.Overlaps(ScreenRect((RectTransform)t)));
        }
    }

    public static string[] TestCheatExpectedClearedStages => TestCheatMath.ReachableClearedStages(
        Resolve<RegionRepository>().RegionDataList, Resolve<StageRepository>().Has).ToArray();

    public static bool TestCheatUnlocked
    {
        get
        {
            var regions = Resolve<RegionRepository>().RegionDataList;
            var stages = Resolve<StageRepository>();
            var tables = regions.SelectMany(r => r.stages).Where(stages.Has).Select(id => stages.Get(id).shopTable)
                .Where(id => !string.IsNullOrEmpty(id)).Distinct().Select(Resolve<ShopRulesRepository>().Get);
            return Progress.ClearedStageIdList.SequenceEqual(TestCheatExpectedClearedStages)
                && SoulStones == Math.Min(TestCheatMath.SoulStoneGrant(tables), TestCheatMath.SoulStoneCheatCap)
                && TestCheatHeroesMatch(Resolve<HeroLevelData>().maxLevel, "경험치 MAX");
        }
    }

    public static bool TestCheatReset => Progress.ClearedStageIdList.Count == 0 && SoulStones == 0 &&
        TestCheatHeroesMatch(1, "경험치 0/");

    private static bool TestCheatHeroesMatch(int level, string experience)
    {
        var lobby = Resolve<UI_LobbyView>();
        var heroes = Progress.Snapshot().heroes;
        var cards = lobby.GetComponentsInChildren<UI_CharacterCardView>();
        return cards.Length == heroes.Count && heroes.All(h => h.level == level && h.exp == 0)
            && cards.All(card => card.NameText.EndsWith($" Lv {level}") &&
                card.GetComponentsInChildren<Text>().Any(t => t.text.StartsWith(experience)));
    }
}
#endif
