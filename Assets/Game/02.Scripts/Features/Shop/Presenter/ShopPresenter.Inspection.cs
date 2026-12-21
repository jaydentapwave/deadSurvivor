using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public sealed partial class ShopPresenter
{
    private readonly CombatRulesRepository _combatRules;
    private BagItem _purchaseMark;
    private int _purchaseMember;
    private bool _purchaseValid, _purchaseBonus;

    private EquipmentStatService Calculator(BagModel model) =>
        new(_items, _combatRules, new BagPlacementInfo(model, _grades, _items));

    private string Hero(int member) => _characters.Get(_party.MemberList[member].CharacterId).Name;

    private void RenderInspection(LabCatalog lab, ShopSlotDisplay[] offers, string[] tabs)
    {
        _purchaseMark = null;
        _purchaseBonus = false;
        var text = new StringBuilder();
        var stats = new StringBuilder();
        string purchase = null, sale = null;
        bool canBuy = false, canSell = false;
        var feedback = Reason(_shop.LastResult, lab);
        int member = _shop.Member;
        using var copy = _bags.CreateCopy();
        if (_shop.SelectedSlot >= 0)
        {
            var slot = _shop.Slots[_shop.SelectedSlot];
            var previous = _service.Owned(slot.ItemId);
            var result = _service.PrepareLab(copy, slot, member, _service.Placement, out int owner, out var item, out int refund);
            _purchaseMember = owner;
            _purchaseValid = result == ShopResult.NewItem || result == ShopResult.LevelUp;
            _purchaseMark = item;
            var data = _items.Get(slot.ItemId);
            Describe(text, data, slot.Grade);
            if (owner >= 0)
            {
                member = owner;
            }
            if (previous != null && _purchaseValid)
            {
                text.AppendLine($"{Hero(member)} {(item.Grade > previous.Grade ? "등급 상승" : item.Exp != previous.Exp ? "경험치 증가" : "변화 없음")} · {_grades.Get(previous.Grade).Name} 경험치 {previous.Exp} → {_grades.Get(item.Grade).Name} 경험치 {item.Exp}");
            }
            if (_purchaseValid && data.Mode != ItemMode.Passive && previous == null)
            {
                var old = _items.Get(_service.EquippedWeapon(member).ItemId);
                text.AppendLine($"{old.Name} 교체  ·  {refund} 환급\n{old.Skill.Name} → {data.Skill.Name}");
                foreach (var equipped in _bags.GetBag(member))
                {
                    var remaining = copy.FindItem(equipped.Uid, out _);
                    if (remaining != null && Active(_bags, member, equipped) && !Active(copy, member, remaining))
                    {
                        text.AppendLine($"<color=#FF9B8F>추가 효과 해제 · {_items.Get(equipped.ItemId).Name}</color>");
                    }
                }
            }
            if (data.Mode == ItemMode.Passive && previous == null)
            {
                Recommend(text, slot, tabs);
            }
            if (_purchaseValid)
            {
                _purchaseBonus = data.BonusEffect == ItemEffectKind.None || Active(copy, member, item);
                BonusState(text, copy, member, item);
                Sheet(stats, member, copy, "현재 → 구매 후");
            }
            else
            {
                text.AppendLine(Reason(result, lab));
                if (_purchaseMark == null && _service.Placement is BagTarget blocked)
                {
                    _purchaseMember = blocked.Member;
                    _purchaseMark = new BagItem(copy.NextUid, slot.ItemId, slot.Grade, 0, blocked.X, blocked.Y);
                }
            }
            canBuy = _purchaseValid && _progress.SoulStones.CurrentValue >= slot.Price;
            if (_progress.SoulStones.CurrentValue < slot.Price)
            {
                text.AppendLine(lab.Text("poor"));
            }
            purchase = $"{Hero(member)} · {slot.Price} 구매";
            if (canBuy)
            {
                int balance = _progress.SoulStones.CurrentValue - slot.Price + refund;
                purchase += $"  |  잔액 {balance}";
            }
        }
        else if (_shop.SelectedUid > 0)
        {
            var item = _bags.FindItem(_shop.SelectedUid, out int owner);
            var data = _items.Get(item.ItemId);
            Describe(text, data, item.Grade);
            BonusState(text, _bags, owner, item);
            text.AppendLine($"{Hero(owner)} 보유 · 경험치 {item.Exp}/{_grades.Get(item.Grade).ExpToNext}");
            canSell = owner == member && _service.CanSell(item);
            if (data.Mode == ItemMode.Passive)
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
                Sheet(stats, member, null);
            }
        }
        else
        {
            Sheet(stats, member, null);
        }

        var art = _sprites.LoadH1();
        _view.SetCaravan(art.Caravan);
        for (int i = 0; i < tabs.Length; i++)
        {
            _view.ShowOwner(i, art.Get(_party.MemberList[i].CharacterId)?.Portrait);
        }
        RenderBags();
        _view.UpdateUI(_progress.SoulStones.CurrentValue, offers, tabs, _shop.Member, text.ToString().TrimEnd(),
            feedback, canBuy, canSell, lab, purchase, sale, _run.Outcome.CurrentValue == RunOutcome.Win, stats.ToString().TrimEnd());
    }

    private string Reason(ShopResult? result, LabCatalog lab) => result switch
    {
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
            var position = i == _shop.Member ? _service.Placement : null;
            if (_service.PrepareLab(copy, slot, i, position, out _, out var item, out _) != ShopResult.NewItem ||
                !Active(copy, i, item))
            {
                continue;
            }

            var weapon = _items.Get(_service.EquippedWeapon(i).ItemId);
            var ids = copy.GetBag(i).Select(entry => entry.ItemId).ToArray();
            int index = Array.IndexOf(ids, weapon.Id);
            var character = _characters.Get(_party.MemberList[i].CharacterId);
            int level = _progress.Hero(character.Id).level;
            var beforeIds = _bags.GetBag(i).Select(entry => entry.ItemId).ToArray();
            var before = Calculator(_bags).Calculate(i, character, beforeIds, Array.IndexOf(beforeIds, weapon.Id), level);
            var after = Calculator(copy).Calculate(i, character, ids, index, level);
            // 기본 가속만으로 상한에 닿으면 인접 추가 가속의 이득은 없다.
            if (data.BaseEffect == ItemEffectKind.Haste)
            {
                before.Haste = Mathf.Min(_combatRules.Rules.HasteCap,
                    before.Haste + data.BaseValue * _grades.Get(item.Grade).Mult);
            }
            if (!GainsBonus(data.BonusEffect, before, after))
            {
                continue;
            }

            tabs[i] += "  <color=#8CFFCB>추천</color>";
            candidates.Add($"{Hero(i)} · {weapon.Name} ({item.X + 1}, {item.Y + 1})");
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

    private void Describe(StringBuilder text, ItemData item, int grade)
    {
        var shape = new List<Vector2Int>();
        BagRules.GetCells(item.Shape, 0, shape);
        string footprint = string.Join("/", Enumerable.Range(0, shape.Max(c => c.y) + 1)
            .Select(y => string.Concat(Enumerable.Range(0, shape.Max(c => c.x) + 1)
                .Select(x => shape.Contains(new Vector2Int(x, y)) ? "■" : "□"))));
        var tier = _grades.Get(grade);
        text.AppendLine($"<size=15><b><color=#FFCF63>{item.Name} · {tier.Name}</color></b></size>  <size=10>{footprint}</size>");
        if (item.Mode != ItemMode.Passive)
        {
            int owner = _service.WeaponOwner(item.Id);
            text.AppendLine((owner >= 0 ? Hero(owner) : "출전 대상 없음") + " 전용 · " + (item.Mode == ItemMode.Projectile ? $"투사체 {1 + item.Skill.ExtraShots}발" : ItemEffectText.GetModeText(item.Mode)));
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

    private static string Skill(ItemData item)
    {
        var skill = item.Skill;
        var traits = new List<string> { ItemEffectText.GetModeText(item.Mode) };
        if (skill.Taunt)
        {
            traits.Add("도발");
        }
        if (skill.Pierce > 0)
        {
            traits.Add($"관통 {skill.Pierce}");
        }
        if (skill.ExtraShots > 0)
        {
            traits.Add($"{1 + skill.ExtraShots}발");
        }
        if (skill.Chain > 0)
        {
            traits.Add($"추가 연쇄 {skill.Chain}");
        }
        return $"{skill.Name} ({string.Join(" · ", traits)})";
    }

    private void Sheet(StringBuilder text, int member, BagModel after, string heading = "")
    {
        var character = _characters.Get(_party.MemberList[member].CharacterId);
        int level = _progress.Hero(character.Id).level;
        text.AppendLine($"<b><color=#79F5DA>{character.Name} Lv {level}   {heading}</color></b>");
        var details = new StringBuilder();
        var before = Values(_bags);
        var next = after == null ? before : Values(after);
        if (after == null)
        {
            text.AppendLine(next.weapon);
        }
        else if (before.weapon == next.weapon)
        {
            details.AppendLine(next.weapon);
        }
        if (before.shots + next.shots > 0)
        {
            Line("스킬 발사체(발)", before.shots, next.shots);
        }
        Line(next.heal ? "기본 치유" : "기본 공격", before.power, next.power);
        Line("간격(초)", before.period, next.period, true);
        Line("기본 사거리(m)", before.range, next.range);

        Line("자기 회복", before.stats.Heal, next.stats.Heal);
        if (before.stats.Heal + next.stats.Heal > 0)
        {
            Line("회복 주기(초)", _combatRules.Rules.HealPeriod / (1 + before.stats.Haste),
                _combatRules.Rules.HealPeriod / (1 + next.stats.Haste), true);
        }
        Line("최대 체력", before.stats.MaxHp, next.stats.MaxHp);
        Line("방어(%)", before.stats.Defense * 100, next.stats.Defense * 100);
        Line("보호막", before.stats.Shield, next.stats.Shield);

        Line("스킬 위력", before.skillPower, next.skillPower);
        Line("재사용(초)", before.cooldown, next.cooldown, true);
        Line("스킬 사거리(m)", before.skillRange, next.skillRange);
        if (before.pierce + next.pierce > 0)
        {
            Line("관통", before.pierce, next.pierce);
        }
        if (before.chain + next.chain > 0)
        {
            Line("최대 연쇄 대상", before.chain, next.chain);
        }

        if (before.radius + next.radius > 0)
        {
            Line("폭발 반경(m)", before.radius, next.radius);
        }

        if (after != null)
        {
            text.AppendLine("<color=#79F5DA>그 외 능력치</color>");
        }
        text.Append(details);

        (string weapon, bool heal, float power, float period, float range, CombatStats stats, float skillPower, float cooldown, float skillRange, int shots, int pierce, int chain, float radius) Values(BagModel model)
        {
            var bag = model.GetBag(member);
            var ids = bag.Select(i => i.ItemId).ToArray();
            int index = Array.FindIndex(ids, id => _items.Get(id).Mode != ItemMode.Passive);
            var weapon = _items.Get(ids[index]);
            var calc = Calculator(model);
            var stats = calc.Calculate(member, character, ids, -1, level);
            var action = calc.Calculate(member, character, ids, index, level);
            var basic = _items.BasicAttack(character, weapon);
            return (weapon.Name + " · " + Skill(weapon), basic.Mode == "heal", BasicAttackMath.Power(basic, character, stats, level),
                BasicAttackMath.Period(basic, stats), BasicAttackMath.Range(basic, stats, 1f), stats,
                calc.GetPower(weapon, calc.GetGradeMultiplier(member, index), character, action, level) * weapon.Skill.PowerScale,
                weapon.Skill.Cooldown / (1 + action.Haste), calc.GetRange(weapon, action) * weapon.Skill.RangeScale / _combatRules.Rules.RangeUnit,
                weapon.Mode == ItemMode.Projectile ? 1 + action.ExtraShots + weapon.Skill.ExtraShots : 0,
                weapon.Mode == ItemMode.Projectile ? action.Pierce + weapon.Skill.Pierce : 0,
                weapon.Mode == ItemMode.Chain ? _combatRules.Rules.ChainBaseHits + action.Chain + weapon.Skill.Chain : 0,
                weapon.Mode == ItemMode.Explosion ? _combatRules.Rules.ExplosionRadius * (1 + action.Radius) * weapon.Skill.RadiusScale / _combatRules.Rules.RangeUnit : 0);
        }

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
