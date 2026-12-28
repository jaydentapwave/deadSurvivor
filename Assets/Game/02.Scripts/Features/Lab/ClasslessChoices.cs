using System;
using System.Collections.Generic;
using System.Linq;

internal static class ClasslessChoices
{
    internal static void Propose(SaveData save, LabCatalog catalog, ItemRepository items)
    {
        var state = save.choice;
        if (!string.IsNullOrEmpty(state.pending?.key)) return;
        foreach (var grant in state.grants.ToArray())
        {
            var hero = save.heroes.First(h => h.characterId == grant.heroId);
            var ranks = hero.passives.ToDictionary(p => p.id, p => p.rank);
            var active = hero.activeCards.Select(id => catalog.Cards[id]).ToList();
            var random = new Random(unchecked(save.passiveSeed * 16777619 ^ state.serial));
            var available = catalog.PassivesByOrder.Where(p => ranks.GetValueOrDefault(p.id) < catalog.Rules.maxRank &&
                (p.requires.Length == 0 || p.requires.Any(ranks.ContainsKey))).OrderBy(_ => random.Next()).ToList();
            var selected = new List<LabPassive>();
            void Add(LabPassive card)
            {
                if (card != null && selected.Count < catalog.Rules.choiceCount && available.Remove(card))
                    selected.Add(card);
            }
            var path = Array.IndexOf(catalog.Rules.heroOrder, hero.characterId).ToString();
            foreach (var rank in hero.passives.Take(2))
                path += "-" + (catalog.Cards[rank.id].order - 1);
            if (hero.passives.Count < 3 && catalog.Hands.TryGetValue(path, out var hand))
            {
                foreach (var id in hand) Add(catalog.Cards[id]);
            }
            else
            {
                Add(available.FirstOrDefault(active.Contains));
                Add(available.Where(p => !ranks.ContainsKey(p.id) && active.Any(a => a.links.Contains(p.id)))
                    .OrderByDescending(p => active.Count(a => a.links.Contains(p.id))).FirstOrDefault());
                Add(available.FirstOrDefault(p => !ranks.ContainsKey(p.id) && p.requires.Length == 0 &&
                    active.All(a => a.family != p.family)));
            }
            foreach (var p in available.OrderBy(p => ranks.ContainsKey(p.id)).ToArray()) Add(p);
            state.grants.Remove(grant);
            if (selected.Count == 0) continue;
            state.pending = new FreeOffer { heroId = hero.characterId, key = grant.key, level = grant.level,
                candidateIds = selected.Select(p => p.id).ToArray(),
                offerIds = selected.Select(p => p.id == "blastRadius" && hero.activeCards.Contains("detonate")
                    ? "shortbow" : p.weapon).ToArray() };
            return;
        }
    }

    internal static void Accept(SaveData save, string skillId)
    {
        var choice = save.choice;
        var offer = choice.pending;
        string weapon = offer.offerIds[Array.IndexOf(offer.candidateIds, skillId)];
        bool opening = choice.serial == 0 && offer.heroId == "bruno";
        if (!string.IsNullOrEmpty(weapon))
            choice.reservations.Add(new FreeReservation { key = offer.key, itemId = weapon, opening = opening });
        choice.serial++;
        choice.pending = null;
    }
}
