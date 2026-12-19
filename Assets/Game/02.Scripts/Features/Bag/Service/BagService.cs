using System.Linq;

// 가방 조작(기획서 A5·A6)과 장착 목록 맞추기(A2). BagModel을 쓰는 유일한 곳.
// Try*는 주어진 모델(원본 또는 미리보기·계획용 복사본)에 규칙만 적용한다: 모든 확인을 먼저 하고 성공일 때만 쓴다.
// 상점에서는 복사본을 저장한 뒤 가방과 장착 목록을 반영한다.
public class BagService
{
    private readonly ProgressModel _progress;
    private readonly ProgressService _progressService;
    private readonly BagModel _bagModel;
    private readonly RunModel _runModel;
    private readonly PartyModel _partyModel;
    private readonly PartyService _partyService;
    private readonly ItemRepository _itemRepository;
    private readonly BagRulesData _rules;

    public BagService(BagModel bagModel, RunModel runModel, PartyModel partyModel, PartyService partyService,
        ItemRepository itemRepository, BagRulesRepository bagRulesRepository, ProgressModel progress, ProgressService progressService)
    {
        _progress = progress;
        _progressService = progressService;
        _bagModel = bagModel;
        _runModel = runModel;
        _partyModel = partyModel;
        _partyService = partyService;
        _itemRepository = itemRepository;
        _rules = bagRulesRepository.Rules;
    }

    // 캐릭터별로 저장한 배낭과 다음 Uid를 이어서 사용한다.
    public void ResetRun()
    {
        var memberList = _partyModel.MemberList;
        _bagModel.Reset(memberList.Count, _progress.NextUid);
        for (int member = 0; member < memberList.Count; member++)
        {
            foreach (var item in _progress.Hero(memberList[member].CharacterId).items)
                _bagModel.AddToBag(member, item.ToBagItem());
        }
        Commit(true);
    }

    public SaveData WriteBack(BagModel source) => _progressService.SetBags(source, _partyModel.MemberList);

    public void Adopt(BagModel source)
    {
        _bagModel.Reset(source.MemberCount, source.NextUid);
        for (int member = 0; member < source.MemberCount; member++)
            foreach (var item in source.GetBag(member)) _bagModel.AddToBag(member, item.Clone());
        Commit(true);
    }

    // 로비로 갈 때: 이번 판의 가방을 비운다
    public void Clear()
    {
        _bagModel.Reset(0);
        _bagModel.IncrementVersion();
    }

    public bool Drop(int uid, int member, int x, int y, int rotation, out BagFailReason reason)
    {
        if (!CanEdit(out reason))
        {
            return false;
        }

        if (_runModel.Phase.CurrentValue == RunPhase.Prep)
            return Commit(TryDrop(_bagModel, uid, member, x, y, rotation, out reason));

        using var copy = _bagModel.CreateCopy();
        if (!TryDrop(copy, uid, member, x, y, rotation, out reason)) return false;
        if (_progressService.Commit(WriteBack(copy)) != SaveResult.Saved)
        {
            reason = BagFailReason.SaveFailed;
            return false;
        }
        Adopt(copy);
        return true;
    }

    // 집은 아이템을 대상에 적용(기획서 C절 "적용")
    public bool Apply(int uid, int rotation, BagTarget target, out BagFailReason reason)
    {
        return Drop(uid, target.Member, target.X, target.Y, rotation, out reason);
    }

    // 빈 칸에 놓을 수 있으면 원래 자리에서 빼고 가방 끝에 붙인다.
    public bool TryDrop(BagModel model, int uid, int member, int x, int y, int rotation, out BagFailReason reason)
    {
        var item = model.FindItem(uid, out var owner);
        if (item == null)
        {
            return NotFound(uid, out reason);
        }

        if (member < 0 || member >= model.MemberCount)
        {
            GameLogger.LogError($"[BagService] Member {member} out of 0..{model.MemberCount - 1}");
            reason = BagFailReason.NotFound;
            return false;
        }

        var bag = model.GetBag(member);
        if (!CanMove(item, owner, member))
        {
            reason = CanChange(owner) && CanChange(member) ? BagFailReason.WeaponOwner : BagFailReason.Locked;
            return false;
        }

        var shape = _itemRepository.Get(item.ItemId).Shape;
        if (!BagRules.Fits(bag, uid, shape, rotation, x, y, _itemRepository, _rules.BagWidth, _rules.BagHeight, out reason))
        {
            return false;
        }

        model.RemoveItem(item);
        item.Rotation = ((rotation % 4) + 4) % 4;
        item.X = x;
        item.Y = y;
        model.AddToBag(member, item);
        return true;
    }

    public bool TryApply(BagModel model, int uid, int rotation, BagTarget target, out BagFailReason reason)
    {
        return TryDrop(model, uid, target.Member, target.X, target.Y, rotation, out reason);
    }

    // 가방 칸에 놓을 수 있는지 원본을 그대로 두고 확인한다
    public bool CanPlace(BagModel model, int uid, int member, int x, int y, int rotation)
    {
        var item = model.FindItem(uid, out var owner);
        if (item == null || !CanMove(item, owner, member))
        {
            return false;
        }

        var bag = model.GetBag(member);
        var shape = _itemRepository.Get(item.ItemId).Shape;
        return BagRules.Fits(bag, uid, shape, rotation, x, y, _itemRepository, _rules.BagWidth, _rules.BagHeight, out _);
    }

    private bool CanMove(BagItem item, int owner, int member) =>
        CanChange(owner) && CanChange(member) && (LabProfile.Active == LabMode.Main ||
        owner == member || _itemRepository.Get(item.ItemId).Mode == ItemMode.Passive);

    // 상점에서는 쓰러진 대원도 장비를 바꿀 수 있다
    internal bool CanChange(int member) => (_runModel.Phase.CurrentValue == RunPhase.Shop && (LabProfile.Active == LabMode.Main || _runModel.Outcome.CurrentValue == RunOutcome.Win)) || _runModel.Phase.CurrentValue == RunPhase.Squad || _partyService.CanChangeEquipment(member);

    private bool CanEdit(out BagFailReason reason)
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Prep && _runModel.Phase.CurrentValue != RunPhase.Shop)
        {
            GameLogger.LogWarning($"[BagService] Bag change in {_runModel.Phase.CurrentValue}");
            reason = BagFailReason.NotPrep;
            return false;
        }

        reason = BagFailReason.None;
        return true;
    }

    private static bool NotFound(int uid, out BagFailReason reason)
    {
        GameLogger.LogError($"[BagService] No bag item {uid}");
        reason = BagFailReason.NotFound;
        return false;
    }

    // 성공이면 모든 대원 장착 목록 = 가방 목록 id 순서(A2), Version +1
    private bool Commit(bool isApplied)
    {
        if (!isApplied)
        {
            return false;
        }

        var memberList = _partyModel.MemberList;
        for (var member = 0; member < memberList.Count && member < _bagModel.MemberCount; member++)
        {
            memberList[member].SetEquippedItemIdList(_bagModel.GetBag(member).Select(item => item.ItemId));
        }

        _bagModel.IncrementVersion();
        return true;
    }

}
