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
    private readonly RunService _runService;
    private string _noTargetText;
    private string _useText;
    private string _castText;
    private string _firedText;
    private string _coolingText;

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
        _runService = runService;
    }

    public void Initialize()
    {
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
        bool auto = LabProfile.Active == LabMode.Auto;
        if (auto && _useText == null && _runService.Lab != null)
        {
            var texts = _runService.Lab;
            _noTargetText = texts.Text("skillNoTarget");
            _useText = texts.Text("skillUse");
            _castText = texts.Text("skillCasting");
            _firedText = texts.Text("skillFired");
            _coolingText = texts.Text("skillCharging");
        }
        bool inputOpen = _service.SkillInputBlock == SkillRejectReason.None;
        for (int i = 0; i < _hud.MemberStatusViews.Count; i++)
        {
            var views = _hud.MemberStatusViews[i].SkillButtonViews;
            var slots = i < _combat.MemberStateList.Count ? _combat.MemberStateList[i].SkillSlotList : null;
            for (int k = 0; k < views.Count; k++)
            {
                var slot = slots != null && k < slots.Count && (LabProfile.Active == LabMode.Auto || i == _commands.SelectedMember.CurrentValue) ? slots[k] : null;
                var icon = slot?.Item.Icon;
                var (refundFrom, refundTo) = RefundInterval(i, slot);
                if (auto && k == 0 && slot != null)
                {
                    bool ready = inputOpen && _party.MemberList[i].IsAlive && slot.SkillCooldown <= 0 && !slot.IsSkillQueued;
                    bool hasTarget = ready && _service.HasSkillTarget(i, slot);
                    views[k].SetActionState(slot.SkillHitCount, hasTarget, _useText, _castText, _firedText, _coolingText);
                }
                views[k].UpdateUI(string.IsNullOrEmpty(icon) ? null : _atlas.Get(icon), slot?.Item.Skill.Name,
                    slot?.IsSkillQueued == true, slot != null && _party.MemberList[i].IsAlive, slot?.SkillCooldown ?? 0,
                    slot?.LastPeriod > 0 ? slot.SkillCooldown / slot.LastPeriod : 0, slot != null, inputOpen,
                    slot?.LastReject ?? SkillRejectReason.None, refundFrom, refundTo, _noTargetText);
            }
        }
    }

    private (float from, float to) RefundInterval(int member, BattleItemSlot slot)
    {
        if (slot == null || slot.LastPeriod <= 0)
        {
            return default;
        }

        for (int i = _combat.SkillCues.Count - 1; i >= 0; i--)
        {
            var cue = _combat.SkillCues[i];
            if (cue.Kind == SkillCueKind.Passive && cue.Id == "chainSpell" &&
                cue.Member == _party.MemberList[member] && cue.WeaponId == slot.Item.Id)
            {
                return (cue.RefundEndRatio - cue.Amount / slot.LastPeriod, cue.RefundEndRatio);
            }
        }
        return default;
    }
}
