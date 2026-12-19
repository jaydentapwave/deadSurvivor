#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static partial class PlayableProbe
{
    public static void PressLabEntry() => Click(GameObject.Find("LabEntry").GetComponent<Button>());
    public static bool LabShows(string button) => GameObject.Find("LabScreen/" + button)?.GetComponent<Button>() != null;
    public static void PressLab(string button) => Click(GameObject.Find("LabScreen/" + button).GetComponent<Button>());
    public static bool LabCanDepart => GameObject.Find("LabScreen/Depart").GetComponent<Button>().interactable;
    public static bool LabFieldHidden => Resolve<IReadOnlyList<MemberView>>().All(view => !view.gameObject.activeSelf && !view.IsFlashOn);

    // 가장 긴 마력 방벽 설명이 두 번째 구역의 실제 추첨으로 나오게 임시 저장의 추첨 번호만 고정한다.
    public static void PrepareLabCaptureSeed()
    {
        if (!IsTempSave) throw new InvalidOperationException("판정용 저장이 필요합니다");
        var catalog = new LabCatalog(Resolve<ResourceService>());
        var file = new SaveService(Resolve<ISaveFileSystem>(), LabProfile.Directory(SaveService.DefaultDirectory(), LabMode.Command));
        var progress = Resolve<ProgressService>();
        var save = progress.LabSnapshot(file.Load(), catalog);
        var mira = save.heroes.Single(hero => hero.characterId == "mira");
        save.passiveSeed = Enumerable.Range(1,10000).First(seed => catalog.Roll(seed,mira).Any(p => p.id == "manaBarrier"));
        if (file.TrySave(save,out _) != SaveResult.Saved) throw new InvalidOperationException("추첨 번호 저장 실패");
    }

    public static void PreparePassiveCapture()
    {
        if (!IsTempSave) throw new InvalidOperationException("판정용 저장이 필요합니다");
        var catalog = new LabCatalog(Resolve<ResourceService>());
        var file = new SaveService(Resolve<ISaveFileSystem>(), LabProfile.Directory(SaveService.DefaultDirectory(), LabMode.Command));
        var save = Resolve<ProgressService>().LabSnapshot(file.Load(),catalog);
        var sample = new[] { "battleCry", "splitArrow", "spreadingEmber", "protectionPrayer" };
        foreach (string id in sample)
        {
            var row = catalog.PassivesByOrder.Single(p => p.id == id);
            var owner = save.heroes.Single(h => h.characterId == row.characterId);
            owner.level = 2;
            owner.passives = new List<PassiveRank> { new PassiveRank { id = id, rank = 1 } };
        }
        var bruno = save.heroes.Single(h => h.characterId == "bruno");
        save.passiveSeed = Enumerable.Range(1,1000).First(seed => catalog.Roll(seed,bruno).Any(p => p.id == "battleCry"));
        if (file.TrySave(save,out _) != SaveResult.Saved) throw new InvalidOperationException("판정용 저장 실패");
    }

    public static void ArmPassiveCapture(string id)
    {
        var rules = Resolve<LabPassiveCombatRules>();
        var catalog = Resolve<ProgressService>().Lab;
        var row = catalog.PassivesByOrder.Single(p => p.id == id);
        var owner = rules.Owner(row.characterId);
        string name = catalog.Text(id + ".name");
        new GameObject("Capture passive impact").AddComponent<PlayableSkillFreeze>().When = () => owner.PassiveNotice == name;
    }

    public static bool HasPrayerShield => Resolve<PartyModel>().MemberList.Any(m => m.SkillShield > 0);

    public static void ReopenLabEntrance()
    {
        string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        if (root.Length == 0 || LabProfile.Active == LabMode.Main || Resolve<SaveService>().FirstAccessDirectory != LabProfile.Directory(root, LabProfile.Active))
            throw new InvalidOperationException("판정용 저장이 필요합니다");
        StopBot();
        if (!LabProfile.Switch(LabMode.Main, null, Resolve<ISceneReloader>()))
            throw new InvalidOperationException("입구 전환 실패");
    }

    public static int LabSampleBalance { get; private set; }
    public static bool LabSampleReplaced => HasItem(LastBoughtItemId) && IsShopSlotSold(LastBuySlot)
        && LastBuyResult == ShopResult.NewItem.ToString() && SoulStones == LabSampleBalance;

    // 임시 프로필에서 지정 아이템이 실제 추첨되는 시드를 찾아 구매 화면을 재현한다.
    public static void SelectLabWeaponSample(string id)
    {
        string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        if (root.Length == 0 || LabProfile.Active != LabMode.Command ||
            Resolve<SaveService>().FirstAccessDirectory != LabProfile.Directory(root, LabMode.Command))
            throw new InvalidOperationException("시험판 판정용 저장이 필요합니다");
        var service = Resolve<ShopService>();
        var run = Resolve<RunModel>();
        var zone = Resolve<ZoneTravelModel>().CurrentZone.CurrentValue;
        int previousSeed = run.RunSeed.CurrentValue;
        for (int seed = 1; seed <= 2000; seed++)
        {
            run.SetRunSeed(seed);
            service.OpenLab(zone);
            run.SetRunSeed(previousSeed);
            int index = Shop.Slots.FindIndex(s => s.ItemId == id && s.Grade == 0);
            if (index < 0) continue;
            var next = Progress.Snapshot();
            next.soulStones = 46;
            if (Resolve<ProgressService>().Commit(next) != SaveResult.Saved) throw new InvalidOperationException(id);
            TapShopSlot(index);
            var old = service.EquippedWeapon(service.WeaponOwner(id));
            LabSampleBalance = 46 - Shop.Slots[index].Price + service.SalePrice(old.Grade);
            return;
        }
        throw new InvalidOperationException(id);
    }

    public static bool LabHasBarrier => Resolve<RunService>().Choices.Any(p => p.id == "manaBarrier");
    public static string LabChoosing => Resolve<RunService>().ChoosingHero?.characterId;
}
#endif
