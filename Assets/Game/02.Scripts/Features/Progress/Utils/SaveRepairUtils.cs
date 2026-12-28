using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public static class SaveRepairUtils
{
    public static SaveData Restore(SaveData stored, CharacterRepository characters, ItemRepository items, BagRulesData bagRules, int lastGrade, int maxLevel, List<string> warnings, RunRulesData runRules = null, LabCatalog lab = null)
    {
        var data = new SaveData
        {
            version = 1,
            bagShapeRevision = BagShapeMigration.Revision,
            passiveSeed = stored?.passiveSeed ?? 0,
            soulStones = Math.Max(0, stored?.soulStones ?? 0),
            clearedStageIdList = stored?.clearedStageIdList?.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList() ?? new List<string>()
        };
        if (lab != null)
        {
            data.choice = stored?.Copy().choice ?? new FreeChoiceState();
            data.choice.loot ??= new List<SavedItem>();
            foreach (var loot in data.choice.loot)
                if (loot != null) loot.rotation = 0;
            data.choice.reservations ??= new List<FreeReservation>();
            data.choice.reservations.RemoveAll(r => string.IsNullOrEmpty(r?.itemId));
            if (string.IsNullOrEmpty(data.choice.pending?.key)) data.choice.pending = null;
            data.settlement = stored?.settlement ?? new FreeSettlement();
        }
        var byId = new Dictionary<string, HeroSaveData>();
        var knownHeroes = new HashSet<string>(characters.CharacterDataList.Select(c => c.Id));
        foreach (var hero in stored?.heroes ?? new List<HeroSaveData>())
        {
            if (hero == null || !knownHeroes.Contains(hero.characterId) || byId.ContainsKey(hero.characterId))
            {
                warnings.Add("알 수 없거나 중복된 대원");
            }
            else
            {
                byId.Add(hero.characterId, hero);
            }
        }

        var knownItems = items.ItemDataList.ToDictionary(i => i.Id);
        var owned = new HashSet<string>();
        var usedUids = new HashSet<int>();
        var needsUid = new List<SavedItem>();
        var overflow = new List<(HeroSaveData hero, SavedItem item)>();
        int bagArea = bagRules.BagWidth * bagRules.BagHeight;
        int uidLimit = int.MaxValue - BagModel.WaitingCapacity - characters.CharacterDataList.Count * bagArea * (1 + BagShapeMigration.Revision) - 1;
        SavedItem RepairItem(SavedItem item, ItemData definition)
        {
            var value = item.ToBagItem();
            value.Grade = Mathf.Clamp(value.Grade, 0, lastGrade);
            value.Exp = value.Grade == lastGrade ? 0 : Math.Max(value.Exp, 0);
            if (lab != null && definition.Mode != ItemMode.Passive && value.Exp > 0)
            {
                // 구 버전에서 일반 무기 한 자루가 경험치 1이었다. 정상 범위만 한 번 환급한다.
                int units = Math.Min(value.Exp, (2 << value.Grade) - 1);
                data.soulStones = (int)Math.Min(int.MaxValue, data.soulStones + 30L * units);
                value.Exp = 0;
            }
            var repaired = SavedItem.From(value);
            if (value.Grade != item.grade || value.Exp != item.exp)
            {
                warnings.Add(item.itemId + " 등급·경험치 복구");
            }
            return repaired;
        }

        if (stored?.soulStones < 0)
        {
            warnings.Add("음수 영혼석");
        }

        foreach (var character in characters.CharacterDataList)
        {
            bool exists = byId.TryGetValue(character.Id, out var saved);
            var hero = new HeroSaveData
            {
                characterId = character.Id,
                level = Mathf.Clamp(saved?.level ?? 1, 1, maxLevel),
                exp = Math.Max(0, saved?.exp ?? 0)
            };
            if (hero.level == maxLevel)
            {
                hero.exp = 0;
            }

            if (exists && (hero.level != saved.level || hero.exp != saved.exp))
            {
                warnings.Add(character.Id + " 레벨·경험치 복구");
            }

            if (lab != null)
            {
                lab.RestoreRanks(hero, saved?.passives, warnings);
                var learned = hero.passives.Select(p => p.id).ToHashSet();
                hero.activeCards = (saved?.activeCards ?? new List<string>()).Where(learned.Contains).Distinct().Take(3).ToList();
                while (hero.activeCards.RemoveAll(id => !lab.MeetsRequirements(id, hero.activeCards)) > 0) { }
            }
            data.heroes.Add(hero);
            var placed = new List<BagItem>();
            var candidates = saved?.items;
            if (exists && stored.bagShapeRevision is 0 or 1)
            {
                var pending = new List<SavedItem>();
                candidates = BagShapeMigration.Migrate(stored.bagShapeRevision, candidates, knownItems, bagRules, pending, warnings);
                overflow.AddRange(pending.Select(item => (hero, item)));
            }
            // 이전 개정에서 대기 중이던 장비와 이번에 밀린 장비를 함께 보존한다.
            if (exists && stored.bagShapeRevision >= 1 && saved.bagOverflow != null)
            {
                overflow.AddRange(saved.bagOverflow.Take(bagArea * BagShapeMigration.Revision).Select(item => (hero, item)));
            }
            if (lab != null && exists)
            {
                // 무기를 먼저 복구해 손상된 보조품이 마지막 무기를 밀어내지 않게 한다.
                var weapons = new List<SavedItem>();
                var other = new List<SavedItem>();
                foreach (var candidate in candidates ?? new List<SavedItem>())
                {
                    if (candidate?.itemId == null || !knownItems.TryGetValue(candidate.itemId, out var gear)
                        || gear.Mode == ItemMode.Passive)
                    {
                        other.Add(candidate);
                    }
                    else if (candidate.rotation >= 0 && candidate.rotation <= 3
                        && BagRules.Fits(placed, 0, gear.Shape, candidate.rotation, candidate.x, candidate.y,
                            items, bagRules.BagWidth, bagRules.BagHeight, out _))
                    {
                        weapons.Add(candidate);
                    }
                    else
                    {
                        warnings.Add($"{character.Id} 가방의 잘못된 무기 {candidate.itemId}");
                    }
                }
                weapons.AddRange(other);
                candidates = weapons;
            }
            if (!exists)
            {
                var start = bagRules.StartCell;
                var shape = items.Get(character.StartItem).Shape;
                if (!BagRules.FindFirstPlace(placed, 0, shape, items, bagRules, out var first,
                        startX: start.X, startY: start.Y))
                {
                    warnings.Add(character.Id + " 시작 아이템을 놓을 자리가 없음");
                    continue;
                }

                candidates = new List<SavedItem> { new() { itemId = character.StartItem, x = first.x, y = first.y } };
            }

            if (candidates == null)
            {
                continue;
            }

            foreach (var item in candidates)
            {
                if (item?.itemId == null || !knownItems.TryGetValue(item.itemId, out var definition) || ((lab == null || definition.Mode == ItemMode.Passive) && owned.Contains(item.itemId)) || item.rotation < 0 || item.rotation > 3 || !BagRules.Fits(placed, 0, definition.Shape, item.rotation, item.x, item.y, items, bagRules.BagWidth, bagRules.BagHeight, out _))
                {
                    warnings.Add($"{character.Id} 가방의 잘못된 아이템 {item?.itemId}");
                    continue;
                }

                owned.Add(item.itemId);
                var repaired = RepairItem(item, definition);
                hero.items.Add(repaired);
                var value = repaired.ToBagItem();
                // 배치 판정에서 Uid 0은 새 아이템을 뜻한다. 저장 Uid는 모든 가방을 읽은 뒤 확정한다.
                placed.Add(new BagItem(placed.Count + 1, value.ItemId, value.Grade, value.Rotation, value.X, value.Y));
                if (item.uid <= 0 || item.uid >= uidLimit || !usedUids.Add(item.uid))
                {
                    needsUid.Add(repaired);
                    if (exists)
                    {
                        warnings.Add(item.itemId + " Uid 복구");
                    }
                }
            }
        }

        if (lab != null && stored?.waitingWeapons != null)
        {
            foreach (var entry in stored.waitingWeapons)
            {
                if (entry?.itemId == null || !knownItems.TryGetValue(entry.itemId, out var definition)
                    || data.waitingWeapons.Count >= BagModel.WaitingCapacity
                    || (definition.Mode == ItemMode.Passive && !owned.Add(entry.itemId)))
                {
                    warnings.Add("잘못된 공용 아이템");
                    continue;
                }
                var copy = new SavedItem { uid = entry.uid, itemId = entry.itemId,
                    grade = Mathf.Clamp(entry.grade, 0, lastGrade), rotation = 0 };
                if (definition.Mode == ItemMode.Passive && copy.grade < lastGrade)
                    copy.exp = Math.Max(0, entry.exp);
                copy.x = entry.x;
                if (copy.x < 0 || copy.x >= BagModel.WaitingCapacity || data.waitingWeapons.Any(w => w.x == copy.x))
                    copy.x = Enumerable.Range(0, BagModel.WaitingCapacity).First(i => !data.waitingWeapons.Any(w => w.x == i));
                data.waitingWeapons.Add(copy);
                if (copy.uid <= 0 || copy.uid >= uidLimit || !usedUids.Add(copy.uid))
                    needsUid.Add(copy);
            }
        }

        // 기존 배낭과 공용함을 먼저 복구한다. 공간이 나면 다음 로드에서 원주인에게 돌려준다.
        foreach (var (hero, item) in overflow)
        {
            if (item?.itemId == null || !knownItems.TryGetValue(item.itemId, out var definition)
                || item.rotation < 0 || item.rotation > 3
                || ((lab == null || definition.Mode == ItemMode.Passive) && !owned.Add(item.itemId)))
            {
                warnings.Add("잘못된 배낭 회수 아이템");
                continue;
            }
            var copy = RepairItem(item, definition);
            copy.rotation = 0;
            if (copy.uid <= 0 || copy.uid >= uidLimit || !usedUids.Add(copy.uid))
            {
                needsUid.Add(copy);
            }
            var equipped = hero.items.Select((s, i) =>
                new BagItem(i + 1, s.itemId, s.grade, s.rotation, s.x, s.y)).ToList();
            if (BagRules.FindFirstPlace(equipped, 0, definition.Shape, items, bagRules, out var place))
            {
                copy.rotation = place.rotation;
                copy.x = place.x;
                copy.y = place.y;
                hero.items.Add(copy);
            }
            else if (lab != null && data.waitingWeapons.Count < BagModel.WaitingCapacity)
            {
                copy.x = Enumerable.Range(0, BagModel.WaitingCapacity).First(i => !data.waitingWeapons.Any(w => w.x == i));
                copy.y = 0;
                data.waitingWeapons.Add(copy);
            }
            else
            {
                hero.bagOverflow.Add(copy);
            }
        }

        int next = stored?.nextUid ?? 1;
        if (next >= int.MaxValue - needsUid.Count)
        {
            next = 1;
        }

        data.nextUid = Math.Max(next, usedUids.Count == 0 ? 1 : usedUids.Max() + 1);
        foreach (var item in needsUid)
        {
            item.uid = data.nextUid++;
        }

        if (lab != null)
        {
            var choice = data.choice;
            choice.serial = Math.Max(0, choice.serial);
            choice.reservations = choice.reservations.Where(r => !string.IsNullOrEmpty(r.key) &&
                knownItems.TryGetValue(r.itemId, out var gear) && gear.Mode != ItemMode.Passive).ToList();
            var offer = choice.pending;
            choice.grants = (choice.grants ?? new List<FreeSkillGrant>())
                .Where(g => g != null && knownHeroes.Contains(g.heroId) && g.level > 0 && !string.IsNullOrEmpty(g.key)
                    && !(offer?.key == g.key && offer.heroId == g.heroId && offer.level == g.level))
                .GroupBy(g => (g.heroId, g.level, g.key)).Select(group => group.First()).ToList();
            if (choice.buildVersion == 0)
            {
                var legacyIds = new HashSet<string> { "freeStrike", "freeSweep", "freePrecision", "freeMagic",
                    "freeHealing", "freeMastery", "freeBless", "freeWall", "freeHealth", "freeChain", "freeHaste", "freePierce" };
                foreach (var old in byId.Values)
                {
                    var legacy = (old.passives ?? new List<PassiveRank>()).Where(p => p != null && legacyIds.Contains(p.id));
                    foreach (var group in legacy.GroupBy(p => p.id))
                    {
                        int count = (int)Math.Min(3L, group.Sum(p => (long)Math.Clamp(p.rank, 1, 3)));
                        for (int i = 0; i < count; ++i)
                            choice.grants.Add(new FreeSkillGrant { key = $"reselect/{old.characterId}/{group.Key}/{i}",
                                heroId = old.characterId, level = Math.Max(1, old.level) });
                    }
                }
                choice.buildVersion = 1;
            }
            if (offer != null && (!knownHeroes.Contains(offer.heroId) || offer.candidateIds == null ||
                offer.offerIds == null || offer.candidateIds.Length != offer.offerIds.Length ||
                offer.candidateIds.Length < 1 || offer.candidateIds.Length > lab.Rules.choiceCount ||
                offer.candidateIds.Distinct().Count() != offer.candidateIds.Length ||
                offer.candidateIds.Any(id => !lab.PassivesByOrder.Any(p => p.id == id)) ||
                offer.offerIds.Any(id => string.IsNullOrEmpty(id) || !knownItems.TryGetValue(id, out var weapon) || weapon.Mode == ItemMode.Passive)))
            {
                choice.pending = null;
                if (knownHeroes.Contains(offer.heroId))
                {
                    choice.grants.Insert(0, new FreeSkillGrant { heroId = offer.heroId, key = offer.key,
                        level = offer.level > 0 ? offer.level : data.heroes.First(h => h.characterId == offer.heroId).level });
                    ClasslessChoices.Propose(data, lab, items);
                }
                warnings.Add("저장된 자유 장비 후보 복구");
            }
        }
        var order = characters.CharacterDataList.Select(c => c.Id).ToArray();
        // 시작 배낭만 복구하는 호출도 다음 판의 기본 편성을 갖는다.
        runRules ??= new ResourceService().LoadJson<RunRulesData>("Data/Run/run_rules");
        data.lastSquadIdList = SquadRules.Restore(stored?.lastSquadIdList, order, runRules.SquadMinSize,
            runRules.SquadMaxSize, out bool squadRepaired);
        if (squadRepaired) warnings.Add("편성 복구");
        return data;
    }
}
