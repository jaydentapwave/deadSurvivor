using System.Linq;
using NUnit.Framework;

// AC8·AC9·AC10·AC12 — 가방 조작·합성·잠금(기획서 A5), 판의 시작과 끝(A6)
public class BagServiceTests
{
    private const int Bruno = 0;
    private const int Lena = 1;

    private TestRunContext _context;

    [SetUp]
    public void SetUp()
    {
        _context = BagTestItems.CreateContext();
        BagTestItems.SetupBags(_context, new[] { "b_sword" }, new[] { "b_bow" });
    }

    [TearDown]
    public void TearDown() => _context.RunModel.Dispose();


    [Test]
    public void MoveToOtherMemberSyncsBothMembers()
    {
        var whetUid = BagTestItems.AddToBag(_context, "b_whet");
        _context.BagService.Drop(whetUid, Lena, 0, 1, 0, out _);

        Assert.IsTrue(_context.BagService.Drop(whetUid, Bruno, 3, 3, 0, out _));

        CollectionAssert.AreEqual(new[] { "b_bow" }, _context.PartyModel.MemberList[Lena].EquippedItemIdList);
        CollectionAssert.AreEqual(new[] { "b_sword", "b_whet" }, _context.PartyModel.MemberList[Bruno].EquippedItemIdList);
        AssertEquippedMatchesBag(Lena);
        AssertEquippedMatchesBag(Bruno);
    }

    [Test]
    public void MoveInsideSameBagGoesToEnd()
    {
        var whetUid = BagTestItems.AddToBag(_context, "b_whet");
        _context.BagService.Drop(whetUid, Lena, 0, 1, 0, out _);
        var bowUid = BagTestItems.BagItemAt(_context, Lena, 0).Uid;

        Assert.IsTrue(_context.BagService.Drop(bowUid, Lena, 1, 1, 0, out _));

        CollectionAssert.AreEqual(new[] { "b_whet", "b_bow" }, _context.PartyModel.MemberList[Lena].EquippedItemIdList);
        Assert.AreEqual(0, BagTestItems.BagItemAt(_context, Lena, 1).Rotation);
    }

    [Test]
    public void RotatedMoveAndPreviewAreRejectedWithoutMutation()
    {
        var item = BagTestItems.BagItemAt(_context, Lena, 0);
        var version = _context.BagModel.Version.CurrentValue;
        Assert.False(_context.BagService.CanPlace(_context.BagModel, item.Uid, Lena, 3, 0, 1));
        var preview = BagTestItems.CreatePreview(_context).Preview(item.Uid, 1, BagTarget.Cell(Lena, 3, 0));
        Assert.False(preview.IsSuccess);
        Assert.AreEqual(BagFailReason.FixedOrientation, preview.Reason);
        Assert.False(_context.BagService.Drop(item.Uid, Lena, 3, 0, 1, out var reason));
        Assert.AreEqual(BagFailReason.FixedOrientation, reason);
        Assert.AreEqual(version, _context.BagModel.Version.CurrentValue);
        Assert.AreEqual((0, 0, 0), (item.X, item.Y, item.Rotation));
    }

    [Test]
    public void DropOutsideCancels()
    {
        var before = _context.BagModel.GetBag(Lena).Select(item => (item.Uid, item.X, item.Y, item.Rotation)).ToArray();
        Assert.IsFalse(_context.BagService.Drop(before[0].Uid, Lena, -1, 0, 0, out _));
        CollectionAssert.AreEqual(before, _context.BagModel.GetBag(Lena).Select(item => (item.Uid, item.X, item.Y, item.Rotation)));
    }

    [Test]
    public void OutOfBagOverlapAndNotPrepAreRejectedWithoutChange()
    {
        var uid = BagTestItems.AddToBag(_context, "b_wand");
        var version = _context.BagModel.Version.CurrentValue;

        Assert.IsFalse(_context.BagService.Drop(uid, Lena, 2, 1, 0, out var outReason));
        Assert.AreEqual(BagFailReason.OutOfBag, outReason);
        Assert.IsFalse(_context.BagService.Drop(uid, Lena, 1, 0, 0, out var overlapReason));
        Assert.AreEqual(BagFailReason.Overlap, overlapReason);
        _context.RunModel.SetPhase(RunPhase.Battle);
        Assert.IsFalse(_context.BagService.Drop(uid, Lena, 0, 1, 0, out var phaseReason));
        Assert.AreEqual(BagFailReason.NotPrep, phaseReason);

        Assert.AreEqual(version, _context.BagModel.Version.CurrentValue);
        Assert.AreEqual(1, _context.BagModel.GetBag(Lena).Count);
        CollectionAssert.AreEqual(new[] { "b_bow" }, _context.PartyModel.MemberList[Lena].EquippedItemIdList);
    }




    [Test]
    public void DropOnSameKindRejectsOverlap()
    {
        var bowUid = BagTestItems.BagItemAt(_context, Lena, 0).Uid;
        var sourceUid = BagTestItems.AddToBag(_context, "b_bow");

        // 시험용 가로 단궁의 둘째 칸에 겹치고 끝은 경계 안에 둔다.
        Assert.IsFalse(_context.BagService.Drop(sourceUid, Lena, 1, 0, 0, out var reason));
        Assert.AreEqual(BagFailReason.Overlap, reason);

        Assert.AreEqual(1, _context.BagModel.GetBag(Lena).Count);
        Assert.AreEqual(0, _context.BagModel.FindItem(bowUid, out _).Grade);
    }

    [Test]
    public void DownMemberEquipmentIsLockedUntilRevive()
    {
        var lena = _context.PartyModel.MemberList[Lena];
        var bowUid = BagTestItems.BagItemAt(_context, Lena, 0).Uid;
        var whetUid = BagTestItems.AddToBag(_context, "b_whet");
        lena.Hp = 0f;

        Assert.IsFalse(_context.BagService.Drop(whetUid, Lena, 0, 1, 0, out var intoReason));
        Assert.AreEqual(BagFailReason.Locked, intoReason);
        Assert.IsFalse(_context.BagService.Drop(bowUid, Bruno, 0, 1, 0, out var outReason));
        Assert.AreEqual(BagFailReason.Locked, outReason);
        Assert.IsFalse(_context.BagService.Drop(bowUid, Lena, 0, 2, 0, out var locked));
        Assert.AreEqual(BagFailReason.Locked, locked);
        Assert.AreEqual((0, 0), (_context.BagModel.GetBag(Lena)[0].X, _context.BagModel.GetBag(Lena)[0].Y));
        lena.Hp = lena.MaxHp;
        Assert.IsTrue(_context.BagService.Drop(whetUid, Lena, 0, 1, 0, out _));
    }

    [Test]
    public void NewProgressStartsWithStartItems()
    {
        var context = BagTestItems.CreateContext();
        context.RunService.StartRun(7, 0f);

        var memberList = context.PartyModel.MemberList;
        for (var member = 0; member < memberList.Count; member++)
        {
            var bag = context.BagModel.GetBag(member);
            Assert.AreEqual(1, bag.Count);
            Assert.AreEqual(context.CharacterRepository.Get(memberList[member].CharacterId).StartItem, bag[0].ItemId);
            Assert.AreEqual((0, 0, 0, 0), (bag[0].X, bag[0].Y, bag[0].Rotation, bag[0].Grade));
            CollectionAssert.AreEqual(new[] { bag[0].ItemId }, memberList[member].EquippedItemIdList);
        }
    }

    [Test]
    public void ClearOnLobby()
    {
        var context = BagTestItems.CreateContext();
        context.RunService.StartRun(7, 0f);
        context.RunModel.SetPhase(RunPhase.Prep);
        int uid = context.BagModel.GetBag(Bruno)[0].Uid;
        Assert.IsTrue(context.BagService.Drop(uid, Lena, 1, 0, 0, out _));
        int nextUid = context.BagModel.NextUid;
        context.RunModel.SetPhase(RunPhase.Map);
        context.RunService.Abandon();
        context.RunService.ReturnToLobby();
        Assert.AreEqual(0, context.BagModel.MemberCount);

        context.RunService.StartRun(7, 0f);
        Assert.AreEqual(0, context.BagModel.GetBag(Bruno).Count);
        Assert.AreEqual(uid, context.BagModel.GetBag(Lena).Last().Uid);
        Assert.AreEqual(nextUid, context.BagModel.NextUid);
    }

    private void AssertEquippedMatchesBag(int member)
    {
        CollectionAssert.AreEqual(_context.BagModel.GetBag(member).Select(item => item.ItemId),
            _context.PartyModel.MemberList[member].EquippedItemIdList);
    }
}
