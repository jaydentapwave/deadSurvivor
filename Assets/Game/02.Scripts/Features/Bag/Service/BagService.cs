using System.Linq;

// 가방 조작(기획서 A5·A6)과 장착 목록 맞추기(A2). BagModel을 쓰는 유일한 곳.
// Try*는 주어진 모델(원본 또는 미리보기·계획용 복사본)에 규칙만 적용한다: 모든 확인을 먼저 하고 성공일 때만 쓴다.
// 정비와 상점에서는 복사본을 저장한 뒤 가방과 장착 목록을 반영한다.
public class BagService
{
    private readonly ProgressModel _progress;
    private readonly ProgressService _progressService;
    private readonly BagModel _bagModel;
    private readonly RunModel _runModel;
    private readonly PartyModel _partyModel;
    private readonly PartyService _partyService;
    private readonly ItemRepository _itemRepository;
    internal HeroSaveData SavedHero(string id) => _progress.Hero(id);
    internal ItemRepository Items => _itemRepository;
    private readonly BagRulesData _rules;
    private readonly GradeRepository _grades;
    private readonly CharacterRepository _characters;

    public BagService(BagModel bagModel, RunModel runModel, PartyModel partyModel, PartyService partyService,
        ItemRepository itemRepository, BagRulesRepository bagRulesRepository, ProgressModel progress, ProgressService progressService, GradeRepository grades, CharacterRepository characters)
    {
        _characters = characters;
        _grades = grades;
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
        foreach (var item in _progress.WaitingWeapons) _bagModel.AddWaiting(item.ToBagItem());
        for (int member = 0; member < memberList.Count; member++)
        {
            foreach (var item in _progress.Hero(memberList[member].CharacterId).items)
                _bagModel.AddToBag(member, item.ToBagItem());
        }
        Commit(true);
    }

    public SaveData WriteBack(BagModel source)
    {
        var next = _progressService.SetBags(source, _partyModel.MemberList);
        next.waitingWeapons = source.Waiting.Select(SavedItem.From).ToList();
        return next;
    }

    public void Adopt(BagModel source)
    {
        _bagModel.Reset(source.MemberCount, source.NextUid);
        foreach (var item in source.Waiting) _bagModel.AddWaiting(item.Clone());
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

    public bool Drop(int uid, int member, int x, int y, int rotation, out BagFailReason reason, int? hoverUid = null)
    {
        if (!CanEdit(out reason))
        {
            return false;
        }

        using var copy = _bagModel.CreateCopy();
        if (!TryDrop(copy, uid, member, x, y, rotation, out reason, hoverUid)) return false;
        if ((_runModel.Phase.CurrentValue == RunPhase.Prep && !_progressService.CanSave) ||
            _progressService.Commit(WriteBack(copy)) != SaveResult.Saved)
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
        return Drop(uid, target.Member, target.X, target.Y, rotation, out reason, target.HoverUid);
    }

    internal bool CanMerge(BagItem source, BagItem target) =>
        _itemRepository.UsesAutoWeapons && source != null && target != null && source.Uid != target.Uid &&
        source.ItemId == target.ItemId && source.Grade == target.Grade && source.Grade < _grades.LastGrade &&
        _itemRepository.Get(source.ItemId).Mode != ItemMode.Passive;

    internal BagItem MergeTarget(BagModel model, BagItem source, BagTarget place)
    {
        if (!_itemRepository.UsesAutoWeapons || place.Member < 0 || place.Member >= model.MemberCount) return null;
        var bag = model.GetBag(place.Member);
        var target = place.HoverUid.HasValue
            ? bag.FirstOrDefault(w => w.Uid == place.HoverUid.Value)
            : BagRules.FindItemAt(bag, place.X, place.Y, source.Uid, _itemRepository);
        return CanMerge(source, target) ? target : null;
    }

    // 빈 칸에 놓을 수 있으면 원래 자리에서 빼고 가방 끝에 붙인다.
    public bool TryDrop(BagModel model, int uid, int member, int x, int y, int rotation, out BagFailReason reason, int? hoverUid = null)
    {
        var item = model.FindGear(uid, out var owner);
        if (item == null)
        {
            return NotFound(uid, out reason);
        }

        if (member == BagModel.WaitingMember && _itemRepository.UsesAutoWeapons)
            return Store(model, item, owner, x, y, out reason);

        if (member < 0 || member >= model.MemberCount)
        {
            GameLogger.LogError($"[BagService] Member {member} out of 0..{model.MemberCount - 1}");
            reason = BagFailReason.NotFound;
            return false;
        }

        var bag = model.GetBag(member);
        if (!CanMove(item, owner, member))
        {
            reason = (owner < 0 || CanChange(owner)) && CanChange(member) ? BagFailReason.WeaponOwner : BagFailReason.Locked;
            return false;
        }

        var place = BagTarget.Cell(member, x, y);
        var merge = MergeTarget(model, item, hoverUid.HasValue ? place.Hover(hoverUid.Value) : place);
        if (merge != null)
        {
            RemoveSource(model, item, owner);
            merge.Grade++;
            merge.Exp = 0;
            reason = BagFailReason.None;
            return true;
        }

        var shape = _itemRepository.Get(item.ItemId).Shape;
        if (!BagRules.Fits(bag, uid, shape, rotation, x, y, _itemRepository, _rules.BagWidth, _rules.BagHeight, out reason))
        {
            return false;
        }

        RemoveSource(model, item, owner);
        item.Rotation = ((rotation % 4) + 4) % 4;
        item.X = x;
        item.Y = y;
        model.AddToBag(member, item);
        return true;
    }

    public bool TryApply(BagModel model, int uid, int rotation, BagTarget target, out BagFailReason reason)
    {
        return TryDrop(model, uid, target.Member, target.X, target.Y, rotation, out reason, target.HoverUid);
    }

    // 가방 칸에 놓을 수 있는지 원본을 그대로 두고 확인한다
    public bool CanPlace(BagModel model, int uid, int member, int x, int y, int rotation)
    {
        if (member == BagModel.WaitingMember || model.Waiting.Any(w => w.Uid == uid))
        {
            using var copy = model.CreateCopy();
            return TryDrop(copy, uid, member, x, y, rotation, out _);
        }
        var item = model.FindItem(uid, out var owner);
        if (item == null || !CanMove(item, owner, member))
        {
            return false;
        }

        var bag = model.GetBag(member);
        var shape = _itemRepository.Get(item.ItemId).Shape;
        return MergeTarget(model, item, BagTarget.Cell(member, x, y)) != null ||
            BagRules.Fits(bag, uid, shape, rotation, x, y, _itemRepository, _rules.BagWidth, _rules.BagHeight, out _);
    }

    private static void RemoveSource(BagModel model, BagItem item, int owner)
    {
        if (owner < 0) model.RemoveWaiting(item);
        else model.RemoveItem(item);
    }

    private bool Store(BagModel model, BagItem item, int owner, int index, int y, out BagFailReason reason)
    {
        reason = BagFailReason.OutOfBag;
        if (index < 0 || index >= BagModel.WaitingCapacity || y != 0) return false;
        reason = BagFailReason.Locked;
        if (owner >= 0 && !CanChange(owner)) return false;
        if (owner >= 0 && !CanRemoveWeapon(model, owner, item))
        {
            if (LabProfile.Free) reason = BagFailReason.LastAttack;
            return false;
        }
        var other = model.WaitingAt(index);
        reason = BagFailReason.Overlap;
        if (other != null && !CanMerge(item, other)) return false;
        RemoveSource(model, item, owner);
        if (other != null) other.Grade++;
        else
        {
            item.X = index;
            item.Y = 0;
            model.AddWaiting(item);
        }
        reason = BagFailReason.None;
        return true;
    }

    internal bool HasAttack(BagModel model, int excludedUid = -1) =>
        Enumerable.Range(0, model.MemberCount).Any(i => _partyModel.MemberList[i].IsAlive &&
            model.GetBag(i).Any(w => w.Uid != excludedUid && _itemRepository.Attacks(w.ItemId)));

    internal bool CanRemoveWeapon(BagModel model, int owner, BagItem item) => LabProfile.Free
        ? !_itemRepository.Attacks(item.ItemId) || HasAttack(model, item.Uid)
        : _itemRepository.Get(item.ItemId).Mode == ItemMode.Passive ||
          model.GetBag(owner).Any(w => w.Uid != item.Uid && _itemRepository.Get(w.ItemId).Mode != ItemMode.Passive);

    private bool CanMove(BagItem item, int owner, int member)
    {
        if (!CanChange(member) || (owner >= 0 && !CanChange(owner))) return false;
        if (LabProfile.Free || LabProfile.Active == LabMode.Main || owner == member) return true;
        var data = _itemRepository.Get(item.ItemId);
        return data.Mode == ItemMode.Passive || (owner < 0 &&
            _characters.Get(_partyModel.MemberList[member].CharacterId).Role == data.Role);
    }

    // 본 게임 상점과 시험판 승리 뒤 마지막 상점에서는 모두 복귀한다.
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
            if (LabProfile.Free) memberList[member].AnchorSlot = Items.Anchor(_bagModel.GetBag(member)).slot;
            memberList[member].SetEquippedItemIdList(_bagModel.GetBag(member).Select(item => item.ItemId));
        }

        _bagModel.IncrementVersion();
        return true;
    }

}
