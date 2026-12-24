using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public sealed partial class ShopPresenter
{
    private readonly CombatRulesRepository _combatRules;
    private EquipmentStatService Calculator(BagModel model) =>
        new(_items, _combatRules, new BagPlacementInfo(model, _grades, _items));

    private string Hero(int member) => _characters.Get(_party.MemberList[member].CharacterId).Name;

    private void RenderInspection(LabCatalog lab, ShopSlotDisplay[] offers, string[] tabs)
    {
        if (_view.Waiting == null)
        {
            _view.CreateWaiting();
            BindBag(_view.Waiting);
        }
        var text = new StringBuilder();
        var stats = new StringBuilder();
        string purchase = null, sale = null;
        bool canBuy = false, canSell = false;
        var feedback = Reason(_shop.LastResult, lab);
        int member = _shop.Member;
        var waiting = _bags.Waiting.FirstOrDefault(w => w.Uid == _shop.SelectedUid);
        bool justBought = _shop.LastResult == ShopResult.NewItem;
        using var copy = _bags.CreateCopy();
        if (_shop.SelectedSlot >= 0)
        {
            var slot = _shop.Slots[_shop.SelectedSlot];
            var data = _items.Get(slot.ItemId);
            bool weapon = data.Mode != ItemMode.Passive;
            var result = _service.PrepareLab(copy, slot, member, null, out int owner, out var item);
            Describe(text, data, slot.Grade);
            if (owner >= 0) member = owner;
            if (result == ShopResult.LevelUp)
            {
                var previous = _service.Owned(slot.ItemId);
                string where = owner < 0 ? "공용 인벤토리" : Hero(owner);
                text.AppendLine($"{where} 보유품 강화");
                text.AppendLine($"{_grades.Get(previous.Grade).Name} 경험치 {previous.Exp} → {_grades.Get(item.Grade).Name} 경험치 {item.Exp}");
                if (owner >= 0) Sheet(stats, owner, copy, "강화 후");
            }
            else if (result == ShopResult.NewItem)
            {
                text.AppendLine("<color=#79F5DA>공용 인벤토리로 이동</color>");
                if (weapon)
                {
                    if (_service.PreviewEquip(copy, member, item)) Sheet(stats, member, copy, "장착 예시");
                    else text.AppendLine("배낭에 빈칸이 부족합니다.");
                }
                else
                {
                    Recommend(text, slot, tabs);
                    copy.RemoveWaiting(item);
                    if (_service.PreviewSupport(copy, member, slot, out var sample))
                    {
                        BonusState(text, copy, member, sample);
                        Sheet(stats, member, copy, "장착 예시");
                    }
                }
            }
            else text.AppendLine(Reason(result, lab));
            canBuy = (result == ShopResult.NewItem || result == ShopResult.LevelUp) &&
                _progress.SoulStones.CurrentValue >= slot.Price;
            if (_progress.SoulStones.CurrentValue < slot.Price) text.AppendLine(lab.Text("poor"));
            string action = result == ShopResult.LevelUp ? "강화" : "구매";
            purchase = $"◆ {slot.Price}  {action}";
            if (canBuy) purchase += $"  ·  잔액 {_progress.SoulStones.CurrentValue - slot.Price}";
        }
        else if (waiting != null)
        {
            var data = _items.Get(waiting.ItemId);
            Describe(text, data, waiting.Grade, waiting.Uid);
            text.AppendLine("공용 인벤토리 · 미장착");
            if (lab.Free) Sheet(stats, member, null);
            if (data.Mode == ItemMode.Passive)
                text.AppendLine($"경험치 {waiting.Exp}/{_grades.Get(waiting.Grade).ExpToNext}");
            text.AppendLine("배낭으로 끌어 장착하세요.");
            canSell = _service.CanSell(waiting);
            sale = $"◆ {_service.SalePrice(waiting.Grade)}  판매";
            if (justBought) feedback = $"{data.Name} 구매 완료  ·  공용 인벤토리 {waiting.X + 1}번 칸";
        }
        else if (_shop.SelectedUid > 0)
        {
            var item = _bags.FindItem(_shop.SelectedUid, out int owner);
            var data = _items.Get(item.ItemId);
            Describe(text, data, item.Grade, item.Uid);
            BonusState(text, _bags, owner, item);
            if (data.Mode == ItemMode.Passive)
                text.AppendLine($"{Hero(owner)} 보유 · 경험치 {item.Exp}/{_grades.Get(item.Grade).ExpToNext}");

            canSell = owner == member && _service.CanSell(item);
            if (data.Mode == ItemMode.Passive || canSell)
            {
                sale = $"{Hero(owner)} · {_service.SalePrice(item.Grade)} 판매";
                copy.RemoveItem(copy.FindItem(item.Uid, out _));
                Sheet(stats, owner, copy, "현재 → 판매 후");
                if (!canSell)
                {
                    text.AppendLine(lab.Text("locked"));
                }
            }
            else
            {
                purchase = "판매 불가";
                text.AppendLine(lab.Text(LabProfile.Free && _service.IsUnlocked(owner) ? "free.noAttack" : _bags.GetBag(member).Count(w => _items.Get(w.ItemId).Mode != ItemMode.Passive) == 1
                    ? "weaponKeep" : "locked"));
                Sheet(stats, member, null);
            }
        }
        else if (justBought) feedback = "구매 완료 · 배낭에 장착했습니다.";

        var art = _sprites.LoadH1();
        _view.SetCaravan(art.Caravan);
        for (int i = 0; i < tabs.Length; i++)
        {
            _view.ShowOwner(i, art.Get(_party.MemberList[i].CharacterId)?.Portrait);
        }
        if (lab.Free && stats.Length == 0) Sheet(stats, member, null);
        RenderBags();
        _view.UpdateUI(_progress.SoulStones.CurrentValue, offers, tabs, _shop.Member, text.ToString().TrimEnd(),
            feedback, canBuy, canSell, lab, purchase, sale, _run.Outcome.CurrentValue == RunOutcome.Win, stats.ToString().TrimEnd());
        _view.ShowTooltip(!justBought && (_shop.SelectedSlot >= 0 || _shop.SelectedUid > 0), waiting != null, feedback);
    }

    private string Reason(ShopResult? result, LabCatalog lab) => result switch
    {
        ShopResult.Rerolled => "상품을 새로 뽑았습니다.",
        ShopResult.NoNewOffers => "새로 뽑을 상품이 없습니다.",
        ShopResult.LastAttack => lab.Text("free.noAttack"),
        ShopResult.WaitingFull => "공용 인벤토리가 가득 찼습니다. 배낭에 직접 끌어 놓으세요.",
        ShopResult.Merged => _shop.LevelUpText,
        ShopResult.SoldItem => "판매 완료",
        ShopResult.Moved => "배낭에 장착했습니다.",
        ShopResult.Stored => "공용 인벤토리에 보관했습니다.",
        ShopResult.WeaponOwner => lab.Text("weaponOwner"),
        ShopResult.Locked => lab.Text("locked"),
        ShopResult.NotEnoughSoulStones => lab.Text("poor"),
        ShopResult.NoSpace => lab.Text("full"),
        ShopResult.Overlap => _service.BagText("bagOverlap"),
        ShopResult.OutOfBag => _service.BagText("bagOutside"),
        ShopResult.SaveFailed or ShopResult.ReloadedExisting => lab.Text("saveError"),
        ShopResult.LevelUp => _shop.LevelUpText,
        _ => ""
    };

    private void Recommend(StringBuilder text, ShopSlot slot, string[] tabs)
    {
        var data = _items.Get(slot.ItemId);
        if (data.BonusTarget == ItemBonusTarget.Any && !data.BonusNeedsAdjacent)
        {
            text.AppendLine("공용 · 어느 대원에게나 같은 조건");
            return;
        }

        var candidates = new List<string>();
        for (int i = 0; i < _bags.MemberCount; i++)
        {
            using var copy = _bags.CreateCopy();
            if (!_service.PreviewSupport(copy, i, slot, out var item) || !Active(copy, i, item))
            {
                continue;
            }

            var ids = copy.GetBag(i).Select(entry => entry.ItemId).ToArray();
            var character = _characters.Get(_party.MemberList[i].CharacterId);
            int level = _progress.Hero(character.Id).level;
            var beforeIds = _bags.GetBag(i).Select(entry => entry.ItemId).ToArray();
            var calculator = Calculator(copy);
            var names = new List<string>();
            int source = Array.IndexOf(ids, item.ItemId);
            for (int k = 0; k < beforeIds.Length; k++)
            {
                if (_items.Get(ids[k]).Mode == ItemMode.Passive || !calculator.IsBonusApplied(i, ids, source, k))
                {
                    continue;
                }
                var before = Calculator(_bags).Calculate(i, character, beforeIds, k, level);
                var after = calculator.Calculate(i, character, ids, k, level);
                if (data.BaseEffect == ItemEffectKind.Haste)
                {
                    before.Haste = Mathf.Min(_combatRules.Rules.HasteCap,
                        before.Haste + data.BaseValue * _grades.Get(item.Grade).Mult);
                }
                if (GainsBonus(data.BonusEffect, before, after))
                {
                    names.Add(_items.Get(ids[k]).Name);
                }
            }
            if (names.Count > 0)
            {
                tabs[i] += "  <color=#8CFFCB>추천</color>";
                candidates.Add($"{Hero(i)} · {string.Join(", ", names)} ({item.X + 1}, {item.Y + 1})");
            }
        }
        text.AppendLine(candidates.Count == 0 ? "추천 없음 · 조건 또는 실효 수치 확인" :
            "추천 후보 · 무기 조건 충족\n" + string.Join("\n", candidates));
    }

    private static bool GainsBonus(ItemEffectKind kind, CombatStats before, CombatStats after) => kind switch
    {
        ItemEffectKind.ExtraShots => after.ExtraShots > before.ExtraShots,
        ItemEffectKind.Pierce => after.Pierce > before.Pierce,
        ItemEffectKind.Chain => after.Chain > before.Chain,
        ItemEffectKind.Radius => after.Radius > before.Radius,
        ItemEffectKind.Haste => after.Haste > before.Haste,
        ItemEffectKind.Attack => after.Attack > before.Attack,
        ItemEffectKind.Range => after.Range > before.Range,
        _ => false
    };

    private bool Active(BagModel model, int member, BagItem item)
    {
        var bag = model.GetBag(member).ToList();
        return Calculator(model).IsBonusActive(member, bag.Select(b => b.ItemId).ToArray(), bag.IndexOf(item));
    }

    private void BonusState(StringBuilder text, BagModel model, int member, BagItem item)
    {
        if (_items.Get(item.ItemId).BonusEffect != ItemEffectKind.None)
        {
            text.AppendLine(Active(model, member, item) ? "추가 효과 조건 충족" : "추가 효과 조건 미충족");
        }
    }

    private static string Role(ItemData data) => data.Id switch
    {
        "sword" => "근접 · 빠른 공격",
        "greatsword" or "axe" => "근접 · 강한 일격",
        "spear" => "근접 · 긴 사거리",
        "mace" => "근접 · 균형형",
        "longbow" or "crossbow" => "원거리 · 장거리 사격",
        "repeater" or "shortbow" => "원거리 · 빠른 사격",
        "throwingknife" => "투척 · 빠른 공격",
        "meteorstaff" => "마법 · 강한 일격",
        "starorb" or "stormtome" => "마법 · 빠른 공격",
        "firestaff" or "wand" => "마법 · 원거리 공격",
        "chalice" => "치유 · 큰 회복",
        "harp" => "치유 · 빠른 회복",
        "relic" or "censer" or "lighthammer" => "치유 · 아군 회복",
        _ => data.BaseEffect switch
        {
            ItemEffectKind.Haste => "보조 · 공격 속도",
            ItemEffectKind.Def => "방어 · 피해 감소",
            ItemEffectKind.Hp => "방어 · 최대 체력",
            ItemEffectKind.Range => "보조 · 사거리",
            ItemEffectKind.Heal => "회복 · 체력 재생",
            _ => "보조 · 공격력"
        }
    };

    private void Describe(StringBuilder text, ItemData item, int grade, int uid = -1)
    {
        var shape = new List<Vector2Int>();
        BagRules.GetCells(item.Shape, 0, shape);
        string footprint = string.Join("/", Enumerable.Range(0, shape.Max(c => c.y) + 1)
            .Select(y => string.Concat(Enumerable.Range(0, shape.Max(c => c.x) + 1)
                .Select(x => shape.Contains(new Vector2Int(x, y)) ? "■" : "□"))));
        var tier = _grades.Get(grade);
        text.AppendLine($"<size=15><b><color=#FFCF63>{item.Name} · {tier.Name}</color></b></size>");
        text.AppendLine($"{Role(item)}  <size=10>{footprint}</size>");
        if (item.Mode != ItemMode.Passive)
        {
            int owner = _service.WeaponOwner(item.Id);
            if (LabProfile.Free)
            {
                for (int i = 0; i < _bags.MemberCount; i++)
                {
                    var hero = _characters.Get(_party.MemberList[i].CharacterId);
                    var saved = _progress.Hero(hero.Id);
                    var basic = _items.BasicAttack(hero, item);
                    var ids = _bags.GetBag(i).Select(w => w.ItemId).Append(item.Id);
                    float power = _items.FreePower(saved, basic, item.Id, _items.WeaponMultiplier(grade), 0,
                        HeroStatMath.Resolve(hero, saved.level).atk, ids);
                    var applicable = _flow.Lab.PassivesByOrder.Where(row => row.slot != "self" &&
                        saved.passives.Any(p => p.id == row.id) && ClasslessChoices.Matches(_items, row, item.Id));
                    string effects = string.Join(" · ", applicable.Select(p => _flow.Lab.Text(p.id + ".name")));
                    float before = BasicAttackMath.Power(basic, hero, default, saved.level) * _items.WeaponMultiplier(grade);
                    string amount = Mathf.Approximately(before, power) ? $"{power:0.##}" : $"{before:0.##} → {power:0.##}";
                    text.AppendLine($"{hero.Name}  {amount}  {effects}");
                }
                bool pair = grade < _grades.LastGrade && _bags.Waiting.Concat(Enumerable.Range(0, _bags.MemberCount)
                    .SelectMany(i => _bags.GetBag(i))).Any(w => w.Uid != uid && w.ItemId == item.Id && w.Grade == grade);
                text.AppendLine($"{shape.Count}칸 · {_items.RangeMeters(item.Id):0.##}m" + (pair ? $" · 합성 시 위력 ×{_items.WeaponMultiplier(1):0.##}" : ""));
            }
            else if (owner >= 0)
            {
                var hero = _characters.Get(_party.MemberList[owner].CharacterId);
                var basic = _items.BasicAttack(hero, item);
                bool heal = basic.Mode == "heal";
                float power = BasicAttackMath.Power(basic, hero, default, _progress.Hero(hero.Id).level) *
                    _items.WeaponMultiplier(grade);
                text.AppendLine($"{Hero(owner)} 전용 · {shape.Count}칸");
                text.AppendLine($"기본 {(heal ? "회복량" : "피해")} {power:0.##}  ·  {basic.Interval:0.##}초");
                text.AppendLine($"사거리 {basic.Range:0.##}m  ·  초당 {power / basic.Interval:0.##}");
                bool pair = grade < _grades.LastGrade && _bags.GetBag(owner).Concat(_bags.Waiting)
                    .Any(w => w.Uid != uid && w.ItemId == item.Id && w.Grade == grade);
                if (pair)
                    text.AppendLine($"<color=#FFCF63>합성 가능 · {_grades.Get(grade + 1).Name}\n{(heal ? "회복량" : "피해")} {power:0.##} → {power * _items.WeaponMultiplier(1):0.##}</color>");
                else text.AppendLine(grade == _grades.LastGrade ? "최고 등급" : "합성하려면 같은 등급의 같은 무기가 필요합니다.");
            }
        }
        if (item.BaseEffect != ItemEffectKind.None)
        {
            text.AppendLine("기본 " + ItemEffectText.GetEffectText(item.BaseEffect, item.BaseValue * tier.Mult));
        }
        if (item.BonusEffect != ItemEffectKind.None)
        {
            bool unconditional = item.BonusTarget == ItemBonusTarget.Any && !item.BonusNeedsAdjacent;
            string condition = unconditional ? "조건 없음" : ItemEffectText.GetTargetText(item.BonusTarget) +
                (item.BonusNeedsAdjacent ? " 무기와 인접" : " 무기");
            text.AppendLine("추가 " + ItemEffectText.GetEffectText(item.BonusEffect, Calculator(_bags).GetBonusValue(item, tier.Mult))
                + " · " + condition);
            if (item.BonusEffect == ItemEffectKind.Pulse)
            {
                text.AppendLine($"{item.EffectInterval:0.#}초마다 반경 {item.EffectRadius / _combatRules.Rules.RangeUnit:0.##}m 안의 적에게 피해");
            }
            if (item.BonusEffect == ItemEffectKind.Share)
            {
                text.AppendLine("자기 회복을 생존한 동료에게 나눔 · 가장 높은 회복률만 적용");
            }
        }
    }

    private void Sheet(StringBuilder text, int member, BagModel after, string heading = "")
    {
        var character = _characters.Get(_party.MemberList[member].CharacterId);
        int level = _progress.Hero(character.Id).level;
        text.AppendLine($"<b><color=#79F5DA>{character.Name} Lv {level}   {heading}</color></b>");
        var details = new StringBuilder();
        var model = after ?? _bags;
        var calc = Calculator(model);
        var ids = model.GetBag(member).Select(i => i.ItemId).ToArray();
        var beforeIds = _bags.GetBag(member).Select(i => i.ItemId).ToArray();
        var before = Calculator(_bags).Calculate(member, character, beforeIds, -1, level);
        var next = calc.Calculate(member, character, ids, -1, level);
        if (_flow.Lab.Free)
        {
            var saved = _progress.Hero(character.Id);
            foreach (var rank in saved.passives)
            {
                var skill = _flow.Lab.PassivesByOrder.First(p => p.id == rank.id);
                int count = ids.Count(id => ClasslessChoices.Matches(_items, skill, id));
                string status = skill.slot == "self" ? _flow.Lab.Text("free.self") : count > 0 ? _flow.Lab.Text("free.applies", count)
                    : _flow.Lab.Text(model.Waiting.Any(w => ClasslessChoices.Matches(_items, skill, w.ItemId)) ? "free.stored" : "free.need");
                text.AppendLine($"{_flow.Lab.Text(rank.id + ".name")} {rank.rank} · {status}");
            }
            var bag = model.GetBag(member);
            int anchor = _items.Anchor(bag).slot;
            if (anchor >= 0) text.AppendLine(_items.AnchorText(bag[anchor].ItemId));
        }
        else text.AppendLine(_flow.Lab.Text(character.BasicAttack.Mode == "heal" ? "healingStats" : "weaponStats"));
        for (int index = 0; index < ids.Length; index++)
        {
            var weapon = _items.Get(ids[index]);
            if (weapon.Mode == ItemMode.Passive)
            {
                continue;
            }
            string Row(EquipmentStatService service, string[] equipped, int slot)
            {
                var basic = _items.BasicAttack(character, weapon);
                var stats = service.Calculate(member, character, equipped, slot, level);
                float power = BasicAttackMath.Power(basic, character, stats, level) * service.GetGradeMultiplier(member, slot);
                float period = BasicAttackMath.Period(basic, stats);
                if (LabProfile.Free)
                {
                    var hero = _progress.Hero(character.Id);
                    power = _items.FreePower(hero, basic, weapon.Id, service.GetGradeMultiplier(member, slot), stats.Attack,
                        HeroStatMath.Resolve(character, level).atk, equipped);
                    period = basic.Interval / (1 + stats.Haste + _items.PassiveValue(hero, "freeHaste") * .01f);
                    if (_items.Tagged(weapon.Id, "projectile")) stats.Pierce += (int)_items.PassiveValue(hero, "freePierce");
                }
                string row = _flow.Lab.Text("weaponRow", weapon.Name, power, period,
                    BasicAttackMath.Range(basic, stats, 1f));
                if (stats.ExtraShots > 0 || stats.Pierce > 0)
                {
                    row += _flow.Lab.Text("weaponShots", 1 + stats.ExtraShots, stats.Pierce);
                }
                return row;
            }
            string line = Row(calc, ids, index);
            int oldIndex = _bags.GetBag(member).ToList().FindIndex(w => w.Uid == model.GetBag(member)[index].Uid);
            var previous = oldIndex < 0 ? null : Row(Calculator(_bags), beforeIds, oldIndex);
            if (previous != null && previous != line)
            {
                text.AppendLine($"<color=#CAD6EA>{previous}</color>");
            }
            text.AppendLine(previous == line ? line : $"<color=#82F1B1>{(previous == null ? "+" : "→")} {line}</color>");
        }
        float bonusHp = _flow.Lab.Free ? HeroStatMath.Resolve(character, level).hp * _items.PassiveValue(_progress.Hero(character.Id), "freeHealth") * .01f : 0;
        Line("최대 체력", before.MaxHp + bonusHp, next.MaxHp + bonusHp);
        Line("방어(%)", before.Defense * 100, next.Defense * 100);
        Line("보호막", before.Shield, next.Shield);
        Line("자기 회복", before.Heal, next.Heal);
        if (before.Heal + next.Heal > 0)
        {
            Line("회복 주기(초)", _combatRules.Rules.HealPeriod / (1 + before.Haste),
                _combatRules.Rules.HealPeriod / (1 + next.Haste), true);
        }
        text.Append(details);

        void Line(string label, float a, float b, bool lowerBetter = false)
        {
            if (Mathf.Approximately(a, b))
            {
                details.AppendLine($"{label}  {a:0.##}");
            }
            else
            {
                string color = (b < a) == lowerBetter ? "#82F1B1" : "#FFAA9D";
                text.AppendLine($"{label}  <color=#CAD6EA>{a:0.##}</color> → <b><color={color}>{b:0.##}</color></b>");
            }
        }
    }
}
