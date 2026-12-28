using VContainer.Unity;

public sealed class SkillButtonPresenter : IInitializable, ILateTickable
{
    private readonly CommandModel _commands;
    private readonly CombatModel _combat;
    private readonly CombatService _service;
    private readonly UI_BattleHudView _hud;
    private readonly PartyModel _party;
    private readonly SpriteAtlasService _atlas;
    private readonly RunModel _run;
    public SkillButtonPresenter(CommandModel commands, CombatModel combat, CombatService service,
        UI_BattleHudView hud, PartyModel party, SpriteAtlasService atlas, RunModel run, RunService runService)
    {
        _commands = commands;
        _combat = combat;
        _service = service;
        _hud = hud;
        _party = party;
        _atlas = atlas;
        _run = run;

    }

    public void Initialize()
    {
        if (LabProfile.Active != LabMode.Main)
        {
            return;
        }
        for (int i = 0; i < _hud.MemberStatusViews.Count; i++)
        {
            var views = _hud.MemberStatusViews[i].SkillButtonViews;
            for (int slot = 0; slot < views.Count; slot++)
            {
                int member = i, k = slot;
                views[k].Button.onClick.AddListener(() => OnSkillClicked(member, k));
            }
        }
    }

    public void OnSkillClicked(int member, int slot)
    {
        if (_service.TryUseSkill(member, slot, out _))
        {
            _hud.MemberStatusViews[member].SkillButtonViews[slot].OnSkillQueued(
                _combat.MemberStateList[member].SkillSlotList[slot].SkillHitCount);
        }
    }

    public void LateTick()
    {
        if (_run.Phase.CurrentValue != RunPhase.Battle) return;
        if (_hud.UsesPortraitCards)
        {
            for (int i = 0; i < _hud.MemberStatusViews.Count; i++)
            {
                var state = i < _combat.MemberStateList.Count ? _combat.MemberStateList[i] : null;
                _hud.MemberStatusViews[i].ShowAutoWeapons(state, _atlas,
                    i < _party.MemberList.Count && _party.MemberList[i].IsAlive, _run.TotalBattleSeconds.CurrentValue);
            }
            return;
        }
        bool inputOpen = _service.SkillInputBlock == SkillRejectReason.None;
        for (int i = 0; i < _hud.MemberStatusViews.Count; i++)
        {
            var views = _hud.MemberStatusViews[i].SkillButtonViews;
            var slots = i < _combat.MemberStateList.Count ? _combat.MemberStateList[i].SkillSlotList : null;
            for (int k = 0; k < views.Count; k++)
            {
                var slot = slots != null && k < slots.Count && i == _commands.SelectedMember.CurrentValue ? slots[k] : null;
                var icon = slot?.Item.Icon;
                views[k].UpdateUI(string.IsNullOrEmpty(icon) ? null : _atlas.Get(icon), slot?.Item.Skill.Name,
                    slot?.IsSkillQueued == true, slot != null && _party.MemberList[i].IsAlive, slot?.SkillCooldown ?? 0,
                    slot?.LastPeriod > 0 ? slot.SkillCooldown / slot.LastPeriod : 0, slot != null, inputOpen,
                    slot?.LastReject ?? SkillRejectReason.None);
            }
        }
    }
}
