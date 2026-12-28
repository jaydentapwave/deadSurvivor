using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace F15
{
    internal class ShopTestFiles : ISaveFileSystem
    {
        internal readonly Dictionary<string, string> Files = new();
        public bool FailRead, FailReplace;
        public int Writes;
        public string Read(string path)
        {
            if (FailRead)
            {
                throw new UnauthorizedAccessException("busy");
            }

            if (!Files.TryGetValue(path, out var text))
            {
                throw new FileNotFoundException();
            }

            return text;
        }

        public void Write(string path, string contents)
        {
            Writes++;
            Files[path] = contents;
        }

        public void CreateDirectory(string path)
        {
        }

        public void Move(string source, string destination)
        {
            Files.Add(destination, Files[source]);
            Files.Remove(source);
        }

        public void Replace(string source, string destination)
        {
            if (FailReplace)
            {
                throw new IOException("replace");
            }

            Files[destination] = Files[source];
            Files.Remove(source);
        }

        public void Delete(string path) => Files.Remove(path);
        public bool Exists(string path) => Files.ContainsKey(path);
    }

    internal static class ShopTestSetup
    {
        public static TestRunContext Open(ShopTestFiles files, int stones = 500)
        {
            var c = new TestRunContext(files: files, saveDirectory: "test");
            var next = c.Progress.Snapshot();
            next.soulStones = stones;
            Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(next));
            c.RunService.StartRun(505, 1);
            c.RunModel.SetPhase(RunPhase.Result);
            c.RunModel.SetOutcome(RunOutcome.Win);
            c.RunService.OpenShop();
            return c;
        }

        public static ShopSlot Offer(TestRunContext c, string item, int grade)
        {
            var offer = new ShopSlot
            {
                ItemId = item,
                Grade = grade,
                Price = c.ShopRules.buyPrices[grade]
            };
            c.Shop.Slots.Clear();
            c.Shop.Slots.Add(offer);
            return offer;
        }

        public static void Abandon(TestRunContext c)
        {
            c.RunService.TogglePause();
            c.RunService.Abandon();
        }

        public static void ExpectReadFailure() => LogAssert.Expect(LogType.Error, new Regex(@"\[SaveService\] 읽기 실패"));
        public static void ExpectWriteFailure() => LogAssert.Expect(LogType.Error, new Regex(@"\[SaveService\] 저장 실패"));
    }

    public class ShopEconomyTests
    {
        [Test]
        public void OneOneFirstWinBuysTwoCommonsAndLevelsUp()
        {
            var c = new TestRunContext();
            c.RunService.StartRun(101, 1);
            var waves = c.Stage.zones.SelectMany(z => z.waves).SelectMany(w => w.enemies).ToArray();
            int kills = waves.Sum(e => e.count);
            int bosses = waves.Where(e => c.MonsterRepository.Get(e.monster).Boss != null).Sum(e => e.count);
            int stones = (kills - bosses) * c.ShopRules.soulStonesPerKill + bosses * c.ShopRules.soulStonesPerBossKill;
            int exp = kills * c.HeroLevels.expPerKill + c.Stage.exp;
            var next = c.ProgressService.SettleRun(c.BagModel, c.PartyModel.MemberList, true, kills, stones, c.Stage.exp, out var soulGain, out var expGain, new List<string>(), c.Stage.MapStageId, 100);
            Assert.AreEqual((stones, exp), (soulGain, expGain));
            Assert.GreaterOrEqual(next.soulStones, 2 * c.ShopRules.buyPrices[0]);
            Assert.IsTrue(next.heroes.All(h => h.level >= 2));
        }
    }

    public class HeroLevelTests
    {
        [TestCase(59, 1, 59)]
        [TestCase(60, 2, 0)]
        [TestCase(150, 3, 0)]
        [TestCase(1000000, 20, 0)]
        public void CarriesExperience(int gain, int level, int remaining)
        {
            var hero = new HeroSaveData
            {
                level = 1
            };
            HeroLevelMath.AddExperience(hero, gain, new ResourceService().LoadJson<HeroLevelData>("Data/Progress/hero_levels"));
            Assert.AreEqual((level, remaining), (hero.level, hero.exp));
        }
    }

    public class HeroStatTests
    {
        [TestCase(1)]
        [TestCase(3)]
        public void LevelAffectsNextDeployment(int level)
        {
            var c = new TestRunContext(files: new ShopTestFiles());
            var saved = c.Progress.Snapshot();
            saved.heroes[0].level = level;
            c.ProgressService.Commit(saved);
            c.RunService.StartRun(11, 1);
            var member = c.PartyModel.MemberList[0];
            var hero = c.CharacterRepository.Get(member.CharacterId);
            var stats = c.CombatModel.MemberStateList[0].Stats;
            Assert.AreEqual(400 + 40 * (level - 1), member.MaxHp);
            float attack = .8f + .04f * (level - 1);
            Assert.AreEqual(Mathf.Min(c.CombatRules.DefCap, hero.Def + .01f * (level - 1)), stats.Defense, .0001);
            Assert.AreEqual(hero.BasicAttack.Power * attack * (1 + stats.Attack), BasicAttackMath.Power(hero.BasicAttack, hero, stats, member.Level), .0001);
            var item = c.ItemRepository.Get(hero.StartItem);
            Assert.AreEqual(item.Power * attack * (1 + stats.Attack), c.EquipmentStatService.GetPower(item, 1, hero, stats, member.Level), .0001);
        }
    }

    public class ShopRollTests
    {
        [TestCase(69, 0), TestCase(70, 1), TestCase(94, 1), TestCase(95, 2), TestCase(99, 2)]
        public void WeightedPickBoundaries(int value, int grade) => Assert.AreEqual(grade, ShopRollMath.WeightedGrade(value, new[] { 70, 25, 5, 0, 0 }));
        [Test]
        public void SeedRoleOrderUniqueLegendaryAndBonus()
        {
            var c = new TestRunContext();
            var roles = c.CharacterRepository.CharacterDataList.Select(h => h.Role).ToArray();
            var items = c.ItemRepository.ItemDataList.ToArray();
            var excluded = new HashSet<string>
            {
                "shortbow"
            };
            for (int seed = 0; seed < 200; seed++)
            {
                var a = ShopRollMath.Roll(seed, c.ShopRules, 1, roles, items, excluded);
                var b = ShopRollMath.Roll(seed, c.ShopRules, 1, roles, items.Reverse(), excluded);
                CollectionAssert.AreEqual(a.Select(s => (s.ItemId, s.Grade)), b.Select(s => (s.ItemId, s.Grade)));
                CollectionAssert.AreEqual(roles, a.Take(4).Select(s => c.ItemRepository.Get(s.ItemId).Role));
                Assert.AreEqual(7, a.Select(s => s.ItemId).Distinct().Count());
                Assert.IsFalse(a.Any(s => excluded.Contains(s.ItemId)));
                Assert.IsTrue(a.Take(6).All(s => !s.Bonus && s.Grade < 3));
                Assert.IsTrue(a.Last().Bonus && a.Last().Grade >= 2 && a.Last().Grade < 4);
            }

            var noArcher = items.Where(i => i.Role == roles[1]).Select(i => i.Id).ToHashSet();
            var skip = ShopRollMath.Roll(202, c.ShopRules, 1, roles, items, noArcher);
            var omitted = ShopRollMath.Roll(202, c.ShopRules, 1, roles.Where(r => r != roles[1]), items, noArcher);
            CollectionAssert.AreEqual(skip.Select(s => (s.ItemId, s.Grade)), omitted.Select(s => (s.ItemId, s.Grade)));
            Assert.AreEqual(2, ShopRollMath.Roll(1, c.ShopRules, 1, roles, items.Take(2), new()).Count);
        }
    }

    public class ItemLevelTests
    {
        [TestCase(0, 1, 1, 1, 1)]
        [TestCase(0, 0, 3, 2, 2)]
        [TestCase(3, 12, 3, 4, 0)]
        public void DuplicateAddsExperience(int grade, int exp, int bought, int expectedGrade, int expectedExp)
        {
            var item = new BagItem(1, "sword", grade, 0, 0, 0)
            {
                Exp = exp
            };
            ItemLevelMath.AddDuplicate(item, bought, new GradeRepository(new ResourceService()).GradeDataList);
            Assert.AreEqual((expectedGrade, expectedExp), (item.Grade, item.Exp));
        }

        [Test]
        public void FullSelectedBagCanBuyForOtherMember()
        {
            var c = ShopTestSetup.Open(new ShopTestFiles());
            c.ShopService.SelectMember(1);
            ShopBuyTests.FillEmptyCells(c, 1);
            ShopTestSetup.Offer(c, "sword", 1);
            Assert.AreEqual(ShopResult.LevelUp, c.ShopService.TryBuy(0));
            Assert.AreEqual(1, c.BagModel.GetBag(0)[0].Grade);
            Assert.AreEqual(1, c.Progress.Hero("bruno").items.Single().grade);
        }
    }

    public class ShopBuyTests
    {
        internal static void FillEmptyCells(TestRunContext c, int member, int spareColumn = -1)
        {
            var single = c.ItemRepository.ItemDataList.First(i => i.Shape.Count == 1);
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    if (x != spareColumn && BagRules.FindItemAt(c.BagModel.GetBag(member), x, y, 0, c.ItemRepository) == null)
                    {
                        c.BagModel.AddToBag(member, new BagItem(c.BagModel.TakeUid(), single.Id, 0, 0, x, y));
                    }
                }
            }
        }

        [TestCase(false), TestCase(true)]
        public void NewItemGoesToFirstFreePlace(bool needsRotation)
        {
            var c = ShopTestSetup.Open(new ShopTestFiles());
            var row = c.ItemRepository.ItemDataList.First(i => i.Shape.Count >= 2 && i.Shape.All(cell => cell.Y == 0) && c.ShopService.Owned(i.Id) == null);
            if (needsRotation)
            {
                FillEmptyCells(c, 0, 3);
            }

            var offer = ShopTestSetup.Offer(c, row.Id, 1);
            var before = c.BagModel.GetBag(0).ToList();
            if (needsRotation)
            {
                Assert.AreEqual(ShopResult.NoSpace, c.ShopService.TryBuy(0));
                Assert.False(offer.Sold);
                Assert.AreEqual(500, c.Progress.SoulStones.CurrentValue);
                CollectionAssert.AreEqual(before, c.BagModel.GetBag(0));
                return;
            }
            var legal = (from y in Enumerable.Range(0, 4)
                         from x in Enumerable.Range(0, 4)
                         where BagRules.Fits(before, 0, row.Shape, 0, x, y, c.ItemRepository, 4, 4, out _)
                         select (0, x, y)).First();

            Assert.AreEqual(ShopResult.NewItem, c.ShopService.TryBuy(0));
            var item = c.BagModel.GetBag(0).Last();
            Assert.AreEqual(legal, (item.Rotation, item.X, item.Y));
            Assert.AreEqual((row.Id, 1, 0), (item.ItemId, item.Grade, item.Exp));
            Assert.IsTrue(offer.Sold);
            Assert.AreEqual(500 - offer.Price, c.Progress.SoulStones.CurrentValue);
            CollectionAssert.AreEqual(c.BagModel.GetBag(0).Select(i => i.ItemId), c.PartyModel.MemberList[0].EquippedItemIdList);
        }

        [TestCase(ShopResult.NotEnoughSoulStones), TestCase(ShopResult.NoSpace), TestCase(ShopResult.Sold), TestCase(ShopResult.NotShop)]
        public void RejectsWithoutChange(ShopResult expected)
        {
            var files = new ShopTestFiles();
            var c = ShopTestSetup.Open(files, expected == ShopResult.NotEnoughSoulStones ? 29 : 30);
            var offer = ShopTestSetup.Offer(c, "ironshield", 0);
            if (expected == ShopResult.NoSpace)
            {
                FillEmptyCells(c, 0);
            }

            if (expected == ShopResult.Sold)
            {
                offer.Sold = true;
            }

            if (expected == ShopResult.NotShop)
            {
                c.RunModel.SetPhase(RunPhase.Map);
            }

            int writes = files.Writes;
            int version = c.BagModel.Version.CurrentValue;
            string before = JsonUtility.ToJson(c.Progress.Snapshot());
            Assert.AreEqual(expected, c.ShopService.TryBuy(0));
            Assert.AreEqual(before, JsonUtility.ToJson(c.Progress.Snapshot()));
            Assert.AreEqual(version, c.BagModel.Version.CurrentValue);
            Assert.AreEqual(expected == ShopResult.Sold, offer.Sold);
            Assert.AreEqual(writes, files.Writes);
        }

        [Test]
        public void ExactSoulStonesBuys()
        {
            var c = ShopTestSetup.Open(new ShopTestFiles(), 30);
            ShopTestSetup.Offer(c, "ironshield", 0);
            Assert.AreEqual(ShopResult.NewItem, c.ShopService.TryBuy(0));
            Assert.AreEqual(0, c.Progress.SoulStones.CurrentValue);
        }
    }

    public class ShopSellTests
    {
        [TestCase(0, 15), TestCase(1, 30)]
        public void LastItemCanBeSold(int grade, int price)
        {
            var c = ShopTestSetup.Open(new ShopTestFiles());
            var item = c.BagModel.GetBag(0).Single();
            item.Grade = grade;
            c.PartyModel.MemberList[0].Hp = 0;
            Assert.AreEqual(ShopResult.SoldItem, c.ShopService.TrySell(item.Uid));
            Assert.AreEqual(500 + price, c.Progress.SoulStones.CurrentValue);
            Assert.IsEmpty(c.BagModel.GetBag(0));
            Assert.IsEmpty(c.PartyModel.MemberList[0].EquippedItemIdList);
        }
    }

    public class ShopMoveTests
    {
        [TestCase(false), TestCase(true)]
        public void MoveToMember(bool full)
        {
            var c = ShopTestSetup.Open(new ShopTestFiles());
            var item = c.BagModel.GetBag(0).Single();
            c.PartyModel.MemberList[0].Hp = 0;
            if (full)
            {
                ShopBuyTests.FillEmptyCells(c, 1);
            }

            Assert.AreEqual(full ? ShopResult.NoSpace : ShopResult.Moved, c.ShopService.TryMoveToMember(item.Uid, 1));
            var moved = c.BagModel.FindItem(item.Uid, out int owner);
            Assert.AreEqual(full ? 0 : 1, owner);
            if (full)
            {
                return;
            }

            Assert.AreEqual((0, 1, 0), (moved.Rotation, moved.X, moved.Y));
            foreach (int i in new[]
            {
                0,
                1
            }

            )
            {
                CollectionAssert.AreEqual(c.BagModel.GetBag(i).Select(b => b.ItemId), c.PartyModel.MemberList[i].EquippedItemIdList);
            }
        }
    }

    public class ProgressSettleTests
    {
        [Test]
        public void ReplaceClearedStagesRoundTrip()
        {
            var files = new ShopTestFiles();
            var c = new TestRunContext(files: files, saveDirectory: "test");
            var old = c.Progress.Snapshot();
            old.clearedStageIdList.Add("stage_1_1");
            Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(old));
            c.ProgressService.Load();
            CollectionAssert.AreEqual(new[] { "stage_1_1" }, c.Progress.ClearedStageIdList);
            using var map = new StageMapModel();
            var service = new StageMapService(map, new RegionRepository(c.ResourceService), new StageRepository(c.ResourceService),
                c.Progress, c.Stage, c.RunService, new RunSettingsModel(c.RunRules), new F16.StageMapServiceTests.Reloader());
            service.Refresh();
            Assert.AreEqual(1, map.RevealedRegionCount);
            Assert.AreEqual("들판", service.ShownSlots[0].Region.name);
            var expected = new[] { "stage_1_1", "stage_1_10" };
            Assert.AreEqual(SaveResult.Saved, c.ProgressService.ReplaceClearedStages(new[] { expected[0], "", expected[0], expected[1] }));
            CollectionAssert.AreEqual(expected, c.Progress.ClearedStageIdList);
            c.ProgressService.Load();
            CollectionAssert.AreEqual(expected, c.Progress.ClearedStageIdList);
        }

        [Test]
        public void ReplaceClearedStagesSaveFailureKeepsModel()
        {
            var files = new ShopTestFiles();
            var c = ShopTestSetup.Open(files);
            var before = c.Progress.ClearedStageIdList.ToArray();
            string stored = files.Read("test/progress.json");
            files.FailReplace = true;
            ShopTestSetup.ExpectWriteFailure();
            Assert.AreEqual(SaveResult.SaveFailed, c.ProgressService.ReplaceClearedStages(new[] { "stage_1_10" }));
            CollectionAssert.AreEqual(before, c.Progress.ClearedStageIdList);
            Assert.AreEqual(stored, files.Read("test/progress.json"));
        }

        private static TestRunContext BossTrial(ShopTestFiles files)
        {
            var trial = new StageRepository(new ResourceService()).Get("stage_1_1_trial");
            trial.startZone = trial.zones.Single(z => z.kind == "boss").id;
            trial.exp = 20;
            return new TestRunContext(stage: trial, files: files, saveDirectory: "test");
        }

        private static void FinishBoss(TestRunContext c)
        {
            c.PrepareZoneClearStep();
            c.RunService.Step(c.RunRules.SimStep);
            Assert.AreEqual(RunOutcome.Win, c.RunModel.Outcome.CurrentValue);
        }

        [Test]
        public void ClearedStageAddedOnceOnWin()
        {
            var files = new ShopTestFiles();
            var c = BossTrial(files);
            for (int victory = 0; victory < 2; victory++)
            {
                c.RunService.StartRun(100, 1);
                Assert.AreEqual(victory > 0, c.RunModel.IsReplay);
                FinishBoss(c);
                int fullExp = c.RunModel.Kills.CurrentValue * c.HeroLevels.expPerKill + 20;
                Assert.AreEqual(victory == 0 ? fullExp : fullExp / 2, c.RunModel.LastExpGain);
                Assert.AreEqual(c.RunModel.RunSoulStones.CurrentValue, c.RunModel.LastSoulGain);
                CollectionAssert.AreEqual(new[] { "stage_1_1" }, c.Progress.ClearedStageIdList);
                CollectionAssert.AreEqual(c.Progress.ClearedStageIdList, BossTrial(files).Progress.ClearedStageIdList);
                c.RunService.OpenStageMap();
            }
        }

        [TestCase(true, 10, 100, 30)]
        [TestCase(true, 10, 50, 15)]
        [TestCase(false, 7, 50, 1)]
        [TestCase(false, 7, 100, 3)]
        public void ReplayExpIsHalved(bool win, int kills, int percent, int expectedExp)
        {
            var c = BossTrial(new ShopTestFiles());
            c.RunService.StartRun(9, 1);
            var next = c.ProgressService.SettleRun(c.BagModel, c.PartyModel.MemberList, win, kills, 10, 20,
                out int stones, out int experience, new(), c.Stage.MapStageId, percent);
            Assert.AreEqual(expectedExp, experience);
            Assert.AreEqual(win ? 10 : 5, stones);
            Assert.AreEqual(win, next.clearedStageIdList.Contains(c.Stage.MapStageId));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LoseDoesNotClear(bool abandon)
        {
            var c = BossTrial(new ShopTestFiles());
            c.RunService.StartRun(9, 1);
            if (abandon) ShopTestSetup.Abandon(c);
            else
            {
                foreach (var member in c.PartyModel.MemberList) member.Hp = 0;
                c.RunService.Step(c.RunRules.SimStep);
            }
            Assert.AreEqual(RunOutcome.Lose, c.RunModel.Outcome.CurrentValue);
            Assert.IsEmpty(c.Progress.ClearedStageIdList);
        }

        [Test]
        public void SaveFailureKeepsClearedList()
        {
            var files = new ShopTestFiles();
            var c = BossTrial(files);
            c.ProgressService.Commit(c.Progress.Snapshot());
            string before = files.Read("test/progress.json");
            c.RunService.StartRun(9, 1);
            files.FailReplace = true;
            ShopTestSetup.ExpectWriteFailure();
            FinishBoss(c);
            Assert.IsEmpty(c.Progress.ClearedStageIdList);
            Assert.AreEqual(before, files.Read("test/progress.json"));
            files.FailReplace = false;
            c.RunService.RetrySettlement();
            int writes = files.Writes;
            c.RunService.RetrySettlement();
            Assert.AreEqual(writes, files.Writes);
            CollectionAssert.AreEqual(new[] { "stage_1_1" }, BossTrial(files).Progress.ClearedStageIdList);
        }

        [Test]
        public void ReloadedExistingDoesNotClear()
        {
            var files = new ShopTestFiles();
            var original = BossTrial(files);
            original.ProgressService.Commit(original.Progress.Snapshot());
            string before = files.Read("test/progress.json");
            files.FailRead = true;
            ShopTestSetup.ExpectReadFailure();
            var c = BossTrial(files);
            c.RunService.StartRun(9, 1);
            files.FailRead = false;
            FinishBoss(c);
            Assert.AreEqual(SaveResult.ReloadedExisting, c.RunModel.SettlementResult);
            Assert.IsEmpty(c.Progress.ClearedStageIdList);
            Assert.AreEqual(before, files.Read("test/progress.json"));
        }

        [TestCase(true), TestCase(false)]
        public void IncludesDownedHeroesAndFloorsOddGains(bool win)
        {
            var c = new TestRunContext(files: new ShopTestFiles());
            c.RunService.StartRun(101, 1);
            c.PartyModel.MemberList[1].Hp = 0;
            var next = c.ProgressService.SettleRun(c.BagModel, c.PartyModel.MemberList, win, 7, 7, c.Stage.exp, out int stones, out int exp, new(), c.Stage.MapStageId, 100);
            Assert.AreEqual(win ? 7 : 3, stones);
            Assert.AreEqual(win ? 7 + c.Stage.exp : 3, exp);
            Assert.AreEqual(stones, next.soulStones);
            Assert.IsTrue(next.heroes.All(hero => hero.exp == exp));
        }

        [Test]
        public void SaveRetryAppliesOnce()
        {
            var files = new ShopTestFiles();
            var c = ShopTestSetup.Open(files);
            c.RunService.ReturnToLobby();
            c.RunService.StartRun(12, 1);
            c.RunModel.AddReward(7, 0);
            c.RunModel.SetKills(7);
            files.FailReplace = true;
            ShopTestSetup.ExpectWriteFailure();
            string before = files.Read("test/progress.json");
            ShopTestSetup.Abandon(c);
            Assert.AreEqual(SaveResult.SaveFailed, c.RunModel.SettlementResult);
            Assert.IsTrue(c.RunModel.IsSettlementComputed);
            Assert.AreEqual(before, files.Read("test/progress.json"));
            Assert.IsFalse(files.Exists("test/progress.json.tmp"));
            Assert.AreEqual(500, c.Progress.SoulStones.CurrentValue);
            c.RunService.ReturnToLobby();
            c.RunService.OpenShop();
            Assert.AreEqual(RunPhase.Result, c.RunModel.Phase.CurrentValue);
            files.FailReplace = false;
            c.RunService.RetrySettlement();
            Assert.AreEqual(SaveResult.Saved, c.RunModel.SettlementResult);
            int writes = files.Writes;
            c.RunService.Step(c.RunRules.SimStep);
            c.RunService.RetrySettlement();
            Assert.AreEqual(writes, files.Writes);
            Assert.AreEqual(503, c.Progress.SoulStones.CurrentValue);
            Assert.AreEqual(3, c.Progress.Hero("bruno").exp);
        }

        [Test]
        public void RereadExistingDiscardsPendingSnapshot()
        {
            var files = new ShopTestFiles();
            var original = ShopTestSetup.Open(files);
            Assert.AreEqual(ShopResult.Moved, original.ShopService.TryMoveToMember(original.BagModel.GetBag(0)[0].Uid, 1));
            string before = files.Read("test/progress.json");
            int writes = files.Writes;
            files.FailRead = true;
            ShopTestSetup.ExpectReadFailure();
            var c = new TestRunContext(files: files, saveDirectory: "test");
            c.RunService.StartRun(12, 1);
            c.RunModel.AddReward(7, 0);
            files.FailRead = false;
            c.RunModel.SetPhase(RunPhase.Prep);
            Assert.False(c.BagService.Drop(c.BagModel.GetBag(0)[0].Uid, 1, 1, 0, 0, out var reason));
            Assert.AreEqual(BagFailReason.SaveFailed, reason);
            Assert.False(c.Save.CanSave);
            c.RunModel.SetPhase(RunPhase.Battle);
            ShopTestSetup.Abandon(c);
            Assert.AreEqual(SaveResult.ReloadedExisting, c.RunModel.SettlementResult);
            Assert.AreEqual(0, c.RunModel.LastSoulGain);
            Assert.AreEqual(500, c.Progress.SoulStones.CurrentValue);
            Assert.AreEqual(2, c.Progress.Hero("lena").items.Count);
            Assert.AreEqual(before, files.Read("test/progress.json"));
            Assert.AreEqual(writes, files.Writes);
            c.RunService.OpenShop();
            Assert.AreEqual(RunPhase.Result, c.RunModel.Phase.CurrentValue);
            c.RunService.ReturnToLobby();
            Assert.AreEqual(RunPhase.Lobby, c.RunModel.Phase.CurrentValue);
        }
    }

    public class SaveServiceTests
    {
        [Test]
        public void ReplaceFailureKeepsOriginal()
        {
            var files = new ShopTestFiles();
            var c = ShopTestSetup.Open(files);
            string before = files.Read("test/progress.json");
            files.FailReplace = true;
            var next = c.Progress.Snapshot();
            next.soulStones++;
            ShopTestSetup.ExpectWriteFailure();
            Assert.AreEqual(SaveResult.SaveFailed, c.ProgressService.Commit(next));
            Assert.AreEqual(before, files.Read("test/progress.json"));
            Assert.IsFalse(files.Exists("test/progress.json.tmp"));
            Assert.AreEqual(500, c.Progress.SoulStones.CurrentValue);
        }
    }

    public class ShopTransactionTests
    {
        [TestCase("buy"), TestCase("sell"), TestCase("move"), TestCase("drop")]
        public void SaveFailureRollsBack(string action)
        {
            var files = new ShopTestFiles();
            var c = ShopTestSetup.Open(files);
            var offer = ShopTestSetup.Offer(c, "ironshield", 0);
            int uid = c.BagModel.GetBag(0)[0].Uid;
            ShopResult Trade() => action switch
            {
                "buy" => c.ShopService.TryBuy(0),
                "sell" => c.ShopService.TrySell(uid),
                "move" => c.ShopService.TryMoveToMember(uid, 1),
                _ => c.ShopService.TryDrop(uid, 0, 0, 1, 0)};
            string before = JsonUtility.ToJson(c.Progress.Snapshot());
            string disk = files.Read("test/progress.json");
            int version = c.BagModel.Version.CurrentValue;
            int nextUid = c.BagModel.NextUid;
            files.FailReplace = true;
            ShopTestSetup.ExpectWriteFailure();
            Assert.AreEqual(ShopResult.SaveFailed, Trade());
            Assert.AreEqual(before, JsonUtility.ToJson(c.Progress.Snapshot()));
            Assert.AreEqual(disk, files.Read("test/progress.json"));
            Assert.AreEqual(version, c.BagModel.Version.CurrentValue);
            Assert.AreEqual(nextUid, c.BagModel.NextUid);
            Assert.AreEqual((uid, 0, 0), (c.BagModel.GetBag(0)[0].Uid, c.BagModel.GetBag(0)[0].X, c.BagModel.GetBag(0)[0].Y));
            Assert.AreEqual("sword", c.PartyModel.MemberList[0].EquippedItemIdList.Single());
            Assert.IsFalse(offer.Sold);
            Assert.IsFalse(files.Exists("test/progress.json.tmp"));
            files.FailReplace = false;
            var expected = action == "buy" ? ShopResult.NewItem : action == "sell" ? ShopResult.SoldItem : ShopResult.Moved;
            Assert.AreEqual(expected, Trade());
            Assert.AreEqual(version + 1, c.BagModel.Version.CurrentValue);
            Assert.AreEqual(action == "buy" ? 470 : action == "sell" ? 515 : 500, c.Progress.SoulStones.CurrentValue);
        }
    }

    public class SaveRoundTripTests
    {
        [Test]
        public void ReopenKeepsAllFieldsAndEquipmentOrder()
        {
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            try
            {
                var c = new TestRunContext(saveDirectory: directory);
                var next = c.Progress.Snapshot();
                next.soulStones = 123;
                next.nextUid = 88;
                next.clearedStageIdList.Add("stage_1_1");
                next.heroes[0].level = 3;
                next.heroes[0].exp = 12;
                next.heroes[0].items.Clear();
                next.heroes[1].items.Add(new SavedItem { uid = 20, itemId = "sword", grade = 2, exp = 3, rotation = 0, x = 3, y = 0 });
                Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(next));
                var loaded = new TestRunContext(saveDirectory: directory);
                Assert.AreEqual(directory, loaded.Save.FirstAccessDirectory);
                Assert.AreEqual(JsonUtility.ToJson(next), JsonUtility.ToJson(loaded.Progress.Snapshot()));
                loaded.RunService.StartRun(11, 1);
                Assert.IsEmpty(loaded.BagModel.GetBag(0));
                CollectionAssert.AreEqual(new[] { "shortbow", "sword" }, loaded.PartyModel.MemberList[1].EquippedItemIdList);
                Assert.AreEqual(88, loaded.BagModel.NextUid);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }
    }

    public class SaveLoadRepairTests
    {
        [Test]
        public void ClearedStagesKeepFirstOccurrenceAndUnknownIds()
        {
            var files = new ShopTestFiles();
            var c = new TestRunContext(files: files, saveDirectory: "test");
            var snapshot = c.Progress.Snapshot();
            snapshot.clearedStageIdList.AddRange(new[] { "stage_1_1", "", "stage_1_1", "stage_9_9" });
            c.ProgressService.Commit(snapshot);
            c.ProgressService.Load();
            CollectionAssert.AreEqual(new[] { "stage_1_1", "stage_9_9" }, c.Progress.ClearedStageIdList);
            c.ProgressService.Commit(c.Progress.Snapshot());
            c.ProgressService.Load();
            CollectionAssert.AreEqual(new[] { "stage_1_1", "stage_9_9" }, c.Progress.ClearedStageIdList);
        }

        [Test]
        public void StartItemScansForwardFromConfiguredCellWithoutRotating()
        {
            var c = new TestRunContext();
            var rules = JsonUtility.FromJson<BagRulesData>("{\"bagWidth\":4,\"bagHeight\":4,\"startCell\":{\"x\":3,\"y\":1}}");
            var data = SaveRepairUtils.Restore(null, c.CharacterRepository, c.ItemRepository, rules, 4, 10, new());
            var sword = data.heroes.Single(hero => hero.characterId == "bruno").items.Single();
            Assert.AreEqual((0, 3, 1), (sword.rotation, sword.x, sword.y));
        }

        [TestCase("{"), TestCase("{\"version\":2}")]
        public void BadSaveBackedUpWithoutReplacingEarlierBackup(string malformed)
        {
            var files = new ShopTestFiles();
            var backups = Enumerable.Range(-2, 5).Select(seconds => $"test/progress.bad-{DateTime.Now.AddSeconds(seconds):yyyyMMdd-HHmmss}.json").ToList();
            foreach (string backup in backups)
            {
                files.Write(backup, "previous");
            }

            files.Write("test/progress.json", malformed);
            files.Write("test/progress.json.tmp", "ignored");
            var c = new TestRunContext(files: files, saveDirectory: "test");
            Assert.IsFalse(files.Exists("test/progress.json.tmp"));
            Assert.IsFalse(files.Exists("test/progress.json"));
            Assert.IsTrue(backups.All(path => files.Read(path) == "previous"));
            Assert.AreEqual(1, files.Files.Count(pair => pair.Key.EndsWith("-1.json") && pair.Value == malformed));
            Assert.AreEqual(0, c.Progress.SoulStones.CurrentValue);
            Assert.IsTrue(c.Progress.Snapshot().heroes.All(h => h.level == 1 && h.items.Count == 1));
        }

        [Test]
        public void RepairsEntriesAndKeepsIndependentUids()
        {
            var files = new ShopTestFiles();
            var c = ShopTestSetup.Open(files);
            var data = c.Progress.Snapshot();
            data.heroes[0].level = 0;
            data.heroes[0].items[0].grade = 9;
            data.heroes[1].items[0].uid = data.heroes[0].items[0].uid;
            data.heroes[2].items[0].uid = 0;
            data.heroes[3].items[0].uid = -1;
            data.heroes[3].items[0].exp = -7;
            data.heroes[0].items.Add(new SavedItem { itemId = "missing" });
            data.heroes[0].items.Add(new SavedItem { itemId = "sword", x = 2 });
            data.heroes[0].items.Add(new SavedItem { itemId = "amulet", x = 8 });
            data.heroes[0].items.Add(new SavedItem { itemId = "whetstone", x = 0 });
            data.heroes.Add(new HeroSaveData { characterId = "ghost" });
            data.soulStones = -1;
            files.Write("test/progress.json", JsonUtility.ToJson(data));
            var loaded = new TestRunContext(files: files, saveDirectory: "test");
            var restored = loaded.Progress.Snapshot();
            var uids = restored.heroes.SelectMany(h => h.items).Select(i => i.uid).ToArray();
            Assert.AreEqual(4, restored.heroes.Count);
            Assert.AreEqual(4, uids.Length);
            Assert.AreEqual(4, uids.Distinct().Count());
            Assert.IsTrue(uids.All(uid => uid > 0 && uid < restored.nextUid));
            Assert.AreEqual((0, 1, 4, 0), (restored.soulStones, restored.heroes[0].level, restored.heroes[0].items.Single().grade, restored.heroes[3].items.Single().exp));
            loaded.RunService.StartRun(1, 1);
            loaded.RunModel.SetPhase(RunPhase.Result);
            loaded.RunModel.SetOutcome(RunOutcome.Win);
            loaded.RunService.OpenShop();
            for (int i = 0; i < 2; i++)
            {
                loaded.ShopService.SelectMember(i);
                loaded.ShopService.SelectItem(uids[i]);
                Assert.AreEqual(uids[i], loaded.Shop.SelectedUid);
                Assert.AreEqual(ShopResult.Moved, loaded.ShopService.TryMoveToMember(uids[i], 2));
            }
        }

        [Test]
        public void AccessFailThenRereadKeepsExisting()
        {
            var files = new ShopTestFiles();
            ShopTestSetup.Open(files);
            string bytes = files.Read("test/progress.json");
            files.FailRead = true;
            ShopTestSetup.ExpectReadFailure();
            var c = new TestRunContext(files: files, saveDirectory: "test");
            Assert.IsFalse(c.Save.CanSave);
            var next = c.Progress.Snapshot();
            int writes = files.Writes;
            ShopTestSetup.ExpectReadFailure();
            Assert.AreEqual(SaveResult.SaveFailed, c.ProgressService.Commit(next));
            files.FailRead = false;
            Assert.AreEqual(SaveResult.ReloadedExisting, c.ProgressService.Commit(next));
            Assert.AreEqual(500, c.Progress.SoulStones.CurrentValue);
            Assert.AreEqual(bytes, files.Read("test/progress.json"));
            Assert.AreEqual(writes, files.Writes);
        }
    }

    public class RunSoulStoneTests
    {
        [Test]
        public void KillsBossDeadEndAndNewRun()
        {
            var stage = new StageRepository(new ResourceService()).Get("stage_1_1_trial");
            stage.startZone = stage.zones.Single(z => z.kind == "deadend").id;
            var files = new ShopTestFiles();
            var c = new TestRunContext(stage: stage, files: files);
            c.RunService.StartRun(11, 1);
            c.PrepareZoneClearStep();
            c.RunService.Step(c.RunRules.SimStep);
            Assert.AreEqual(3 * c.ShopRules.soulStonesPerKill + 30, c.RunModel.RunSoulStones.CurrentValue);
            Assert.AreEqual(1, c.RunModel.ShopBonusSlots.CurrentValue);
            c.RunService.Abandon();
            c.RunService.ReturnToLobby();
            stage.startZone = stage.zones.Single(z => z.kind == "boss").id;
            c.RunService.StartRun(11, 1);
            Assert.AreEqual(0, c.RunModel.RunSoulStones.CurrentValue);
            Assert.AreEqual(0, c.RunModel.ShopBonusSlots.CurrentValue);
            c.PrepareZoneClearStep();
            c.RunService.Step(c.RunRules.SimStep);
            Assert.AreEqual(2 * c.ShopRules.soulStonesPerKill + c.ShopRules.soulStonesPerBossKill, c.RunModel.LastSoulGain);
            Assert.AreEqual(c.RunModel.RunSoulStones.CurrentValue, c.RunModel.LastSoulGain);
        }
    }

    public class SaveTimingTests
    {
        [Test]
        public void OnlySuccessfulShopDropWritesBeforeSettlement()
        {
            var files = new ShopTestFiles();
            var c = new TestRunContext(files: files);
            c.RunService.StartRun(11, 1);
            c.PrepareZoneClearStep();
            c.RunService.Step(c.RunRules.SimStep);
            c.RunModel.SetPhase(RunPhase.Shop);
            Assert.AreEqual(0, files.Writes);
            var uid = c.BagModel.GetBag(0)[0].Uid;
            Assert.IsTrue(c.BagService.Drop(uid, 1, 1, 0, 0, out _));
            c.RunModel.SetPhase(RunPhase.Map);
            Assert.AreEqual(1, files.Writes);
            var hero = c.Save.Load().heroes.Single(h => h.characterId == c.PartyModel.MemberList[1].CharacterId);
            Assert.IsTrue(hero.items.Any(v => v.uid == uid && v.x == 1 && v.y == 0));
            c.RunService.Abandon();
            Assert.AreEqual(2, files.Writes);
        }
    }

    public class ShopFlowTests
    {
        [Test]
        public void VictoryShopLobbyAndNextRun()
        {
            var c = ShopTestSetup.Open(new ShopTestFiles());
            Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
            var uid = c.BagModel.GetBag(0)[0].Uid;
            Assert.AreEqual(ShopResult.Moved, c.ShopService.TryMoveToMember(uid, 1));
            c.RunService.ReturnToLobby();
            c.RunService.OpenShop();
            Assert.AreEqual(RunPhase.Lobby, c.RunModel.Phase.CurrentValue);
            c.RunService.StartRun(18, 1);
            Assert.IsEmpty(c.BagModel.GetBag(0));
            Assert.AreEqual(uid, c.BagModel.GetBag(1).Last().Uid);
            Assert.AreEqual((1, 0, 0), (c.RunModel.Wave.CurrentValue, c.RunModel.Kills.CurrentValue, c.RunModel.RunSoulStones.CurrentValue));
            ShopTestSetup.Abandon(c);
            c.RunService.OpenShop();
            Assert.AreEqual(RunPhase.Result, c.RunModel.Phase.CurrentValue);
        }
    }

    public class ShopPresenterTests
    {
        [Test]
        public void OffersTabsPriceAndReasonReflectState()
        {
            var c = ShopTestSetup.Open(new ShopTestFiles(), 30);
            var view = ZoneMapPresenterTests.SceneView<UI_ShopView>();
            view.gameObject.SetActive(true);
            var offer = ShopTestSetup.Offer(c, "sword", 1);
            offer.Bonus = true;
            var progress = c.Progress.Snapshot();
            progress.heroes.Single(hero => hero.characterId == "bruno").level = 2;
            Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(progress));
            c.RunModel.LeveledHeroes.Add("bruno");
            using var presenter = new ShopPresenter(c.Shop, c.ShopService, c.RunModel, c.RunService, c.Progress, c.PartyModel, c.BagModel, c.CharacterRepository, c.ItemRepository, c.GradeRepository, new SpriteAtlasService(c.ResourceService), view, c.CombatRulesRepository);
            presenter.Initialize();
            var label = view.Slots[0].GetComponentInChildren<UnityEngine.UI.Text>();
            Assert.AreEqual("영혼석 30", view.WalletText);
            StringAssert.Contains("장검", label.text);
            StringAssert.Contains("보너스", label.text);
            StringAssert.Contains("60", label.text);
            ColorUtility.TryParseHtmlString(c.GradeRepository.Get(1).Color, out var expectedColor);
            Assert.AreEqual(expectedColor, label.color);
            StringAssert.Contains("브루노 Lv 2 ▲", view.Tabs[0].GetComponentInChildren<UnityEngine.UI.Text>().text);
            view.Slots[0].onClick.Invoke();
            string Display() => string.Join("\n", view.GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text));
            StringAssert.Contains("레벨 업 일반 → 고급", Display());
            view.Buy.onClick.Invoke();
            StringAssert.Contains("영혼석이 모자랍니다", Display());
            view.Bag.ReportPressed(c.BagModel.GetBag(0)[0].Uid);
            Assert.IsTrue(view.Sell.gameObject.activeSelf);
            Assert.IsFalse(view.Buy.gameObject.activeSelf);
            StringAssert.Contains("판매 15", Display());
            view.Tabs[1].onClick.Invoke();
            Assert.IsFalse(view.Sell.gameObject.activeSelf);
            ShopTestSetup.Offer(c, "ironshield", 0);
            view.Slots[0].onClick.Invoke();
            StringAssert.Contains("새 아이템", Display());
            view.Buy.onClick.Invoke();
            StringAssert.Contains("구매함", label.text);
            Assert.IsFalse(view.Slots[0].interactable);
            Assert.AreEqual("영혼석 0", view.WalletText);
        }
    }

    public class ShopLayoutTests
    {
        [TestCase(640, 360), TestCase(780, 360), TestCase(840, 360), TestCase(480, 360), TestCase(698, 354)]
        public void EightSlotsFitAtAllAspects(int width, int height)
        {
            var source = ZoneMapPresenterTests.SceneView<UI_ShopView>();
            var view = UnityEngine.Object.Instantiate(source);
            try
            {
                var rect = (RectTransform)view.transform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.sizeDelta = new Vector2(width, height);
                view.gameObject.SetActive(true);
                var cards = Enumerable.Range(0, 8).Select(i => new ShopSlotDisplay { Label = $"진열 {i}", Color = Color.white }).ToArray();
                view.UpdateUI(120, cards, new[] { "브루노 Lv 2 ▲", "레나 Lv 2 ▲", "미라 Lv 2 ▲", "볼트 Lv 2 ▲" }, 0, "장검", "새 아이템", true, false);
                Assert.AreEqual(8, view.Slots.Count(b => b.gameObject.activeSelf));
                var elements = view.VisibleElements.ToArray();
                var bounds = elements.Select(t =>
                {
                    var corners = new Vector3[4];
                    t.GetWorldCorners(corners);
                    var min = rect.InverseTransformPoint(corners[0]);
                    var max = rect.InverseTransformPoint(corners[2]);
                    return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                }).ToArray();
                for (int i = 0; i < bounds.Length; i++)
                {
                    var r = bounds[i];
                    Assert.IsTrue(rect.rect.Contains(r.min) && r.xMax <= rect.rect.xMax && r.yMax <= rect.rect.yMax, elements[i].name);
                    Assert.IsTrue(r.width > 0 && r.height > 0, elements[i].name);
                    for (int j = 0; j < i; j++)
                    {
                        Assert.IsFalse(r.Overlaps(bounds[j]), elements[i].name + " / " + elements[j].name);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(view.gameObject);
            }
        }
    }
}
