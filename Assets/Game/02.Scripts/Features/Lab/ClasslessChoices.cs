using System;
using System.Collections.Generic;
using System.Linq;

internal static class ClasslessChoices
{
    internal static bool Matches(ItemRepository items, LabPassive skill, string itemId) =>
        items.Get(itemId).Mode != ItemMode.Passive && skill.tags.All(tag => items.Tagged(itemId, tag));

    internal static int Count(ItemRepository items, LabPassive skill, HeroSaveData hero) =>
        hero.items.Count(w => Matches(items, skill, w.itemId));

    internal static void Propose(SaveData save, LabCatalog catalog, ItemRepository items, string key)
    {
        var state = save.choice;
        var order = catalog.Rules.heroOrder;
        if (!string.IsNullOrEmpty(state.pending?.key)) return;
        for (int offset = 0; offset < order.Length; offset++)
        {
            int owner = (state.cursor + offset) % order.Length;
            var hero = save.heroes.First(h => h.characterId == order[owner]);
            var pool = catalog.PassivesByOrder.Where(p => !hero.passives.Any(rank =>
                rank.id == p.id && rank.rank >= catalog.Rules.maxRank)).OrderBy(p => p.id, StringComparer.Ordinal).ToList();
            if (pool.Count == 0) continue;
            var owned = save.heroes.SelectMany(h => h.items).Concat(save.waitingWeapons).Select(w => w.itemId).ToHashSet();
            var result = new List<string>();
            var offers = new List<string>();
            bool newDirection = state.reservations.Count == 0;
            bool first = state.serial == 0 && owner == 0 && newDirection;
            string[] opening = { "freeSweep", "freeHaste", "freePrecision" };
            bool Equipped(LabPassive p) => p.slot == "weapon" && Count(items, p, hero) > 0;
            bool Common(LabPassive p) => p.slot != "weapon";
            for (int slot = 0; slot < catalog.Rules.choiceCount; slot++)
            {
                var random = new Random(unchecked((save.passiveSeed * 16777619 ^ state.serial) * 16777619 ^ slot));
                var eligible = pool.Where(p => Common(p) || Equipped(p) || newDirection).ToList();
                if (eligible.Count == 0) break;
                var preferred = eligible.Where(p => slot == 0 ? Equipped(p) : slot == 1 ? Common(p) :
                    !Common(p) && !Equipped(p)).ToList();
                if (preferred.Count == 0) preferred = eligible.Where(Equipped).ToList();
                if (preferred.Count == 0) preferred = eligible.Where(Common).ToList();
                if (preferred.Count == 0) preferred = eligible;
                var skill = (first ? eligible.Find(p => p.id == opening[slot]) : null) ?? preferred[random.Next(preferred.Count)];
                pool.Remove(skill);
                result.Add(skill.id);
                string offer = "";
                if (!Common(skill) && !Equipped(skill))
                {
                    var weapons = items.ItemDataList.Where(w => Matches(items, skill, w.Id)).OrderBy(w => w.Id, StringComparer.Ordinal).ToList();
                    var unseen = weapons.Where(w => !owned.Contains(w.Id)).ToList();
                    if (unseen.Count > 0) weapons = unseen;
                    offer = first && skill.id == "freePrecision" ? "longbow" : weapons[random.Next(weapons.Count)].Id;
                    newDirection = false;
                }
                offers.Add(offer);
            }
            if (result.Count == 0) continue;
            state.pending = new FreeOffer { heroId = hero.characterId, key = key,
                candidateIds = result.ToArray(), offerIds = offers.ToArray() };
            return;
        }
    }

    internal static void Accept(SaveData save, LabRules rules, string skillId)
    {
        var choice = save.choice;
        var offer = choice.pending;
        string weapon = offer.offerIds[Array.IndexOf(offer.candidateIds, skillId)];
        if (choice.serial == 0) weapon = "longbow";
        if (!string.IsNullOrEmpty(weapon) && choice.reservations.Count == 0)
            choice.reservations.Add(new FreeReservation { key = offer.key, itemId = weapon, opening = choice.serial == 0 });
        choice.cursor = (Array.IndexOf(rules.heroOrder, offer.heroId) + 1) % rules.heroOrder.Length;
        choice.serial++;
        choice.pending = null;
    }
}
