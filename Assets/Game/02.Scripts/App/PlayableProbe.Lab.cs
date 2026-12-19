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

    public static bool LabHasBarrier => Resolve<RunService>().Choices.Any(p => p.id == "manaBarrier");
    public static string LabChoosing => Resolve<RunService>().ChoosingHero?.characterId;
}
#endif
