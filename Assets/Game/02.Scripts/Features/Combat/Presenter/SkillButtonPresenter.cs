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
        UI_BattleHudView hud, PartyModel party, SpriteAtlasService atlas, RunModel run)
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
        for (int i = 0; i < _hud.MemberStatusViews.Count; i++)
        {
            var views = _hud.MemberStatusViews[i].SkillButtonViews;
            for (int slot = 0; slot < views.Count; slot++)
            {
                int member = i, k = slot;
                if (LabProfile.Active == LabMode.Auto && slot == 0) views[k].UseAutoLayout();
                views[k].Button.onClick.AddListener(() => OnSkillClicked(member, k));
            }
        }
    }

    public void OnSkillClicked(int member, int slot) => _service.TryUseSkill(member, slot, out _);

    public void LateTick()
    {
        if (_run.Phase.CurrentValue != RunPhase.Battle) return;
        for (int i = 0; i < _hud.MemberStatusViews.Count; i++)
        {
            var views = _hud.MemberStatusViews[i].SkillButtonViews;
            var slots = i < _combat.MemberStateList.Count ? _combat.MemberStateList[i].SkillSlotList : null;
            for (int k = 0; k < views.Count; k++)
            {
                var slot = slots != null && k < slots.Count && (LabProfile.Active == LabMode.Auto || i == _commands.SelectedMember.CurrentValue) ? slots[k] : null;
                var icon = slot?.Item.Icon;
                views[k].UpdateUI(string.IsNullOrEmpty(icon) ? null : _atlas.Get(icon), slot?.Item.Skill.Name,
                    slot?.IsSkillQueued == true, slot != null && _party.MemberList[i].IsAlive, slot?.SkillCooldown ?? 0,
                    slot?.LastPeriod > 0 ? slot.SkillCooldown / slot.LastPeriod : 0, slot != null);
            }
        }
    }
}
