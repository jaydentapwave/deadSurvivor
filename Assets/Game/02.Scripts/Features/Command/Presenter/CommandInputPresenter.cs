using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;

public sealed class CommandInputPresenter : IInitializable, ILateTickable
{
    private readonly CommandService _service;
    private readonly CommandModel _commands;
    private readonly CommandRulesData _rules;
    private readonly PartyModel _party;
    private readonly MonsterModel _monsters;
    private readonly CharacterRepository _characters;
    private readonly ViewRulesData _view;
    private readonly JudgmentTerrain _terrain;
    private readonly UI_CommandInputView _input;
    private readonly UI_CommandLineView _line;
    private readonly UI_BattleHudView _hud;
    private readonly RectTransform _top, _bottom;
    private readonly List<CommandCapsule> _capsules = new();
    private int _owner = -1, _pointer;
    private Vector2 _down, _point;
    private MemberCommand _marker;
    private float _markerTime;

    public CommandInputPresenter(CommandService service, CommandModel commands, CommandRulesData rules, PartyModel party,
        MonsterModel monsters, CharacterRepository characters, ViewRulesData view, JudgmentTerrain terrain,
        UI_CommandInputView input, UI_CommandLineView line, UI_BattleHudView hud)
    {
        _service = service; _commands = commands; _rules = rules; _party = party; _monsters = monsters;
        _characters = characters; _view = view; _terrain = terrain; _input = input; _line = line; _hud = hud;
        _top = (RectTransform)hud.transform.Find("TopBar");
        _bottom = (RectTransform)hud.transform.Find("BottomPanel");
    }

    public bool IsDrawing => _owner >= 0;
    public CommandPreview Preview { get; private set; }
    public int PreviewMonsterId { get; private set; } = -1;
    public Vector2 LineEnd { get; private set; }
    public void Initialize()
    {
        _input.Bind(this);
        for (int i = 0; i < _hud.MemberStatusViews.Count; i++)
        {
            int member = i;
            _hud.MemberStatusViews[i].CardButton.onClick.AddListener(() => OnMemberCardClicked(member));
        }
    }

    public void OnMemberCardClicked(int i) => _service.Select(i);
    private Vector3 Foot(Vector2 floor) => IsoProjection.FloorToWorld(floor, _view.WorldScale, _view.VisualTerrain);
    private CommandCapsule Capsule(Vector2 floor, float height, int id, bool monster)
    {
        var world = Foot(floor);
        return new CommandCapsule(_view.Frame.Project(world), _view.Frame.Project(world + _view.Frame.Up * height), id, monster);
    }
    public CommandCapsule MemberCapsule(int i) => Capsule(_party.MemberList[i].Position, _rules.memberPickHeight, i, false);
    public CommandCapsule MonsterCapsule(Monster m) => Capsule(m.Position, _rules.monsterPickHeight, m.Id, true);
    public Vector2 GroundScreenPoint(Vector2 floor) =>
        _view.Frame.Project(IsoProjection.FloorToWorld(floor, _view.WorldScale, _terrain.Grid));

    private void RefreshCapsules()
    {
        _capsules.Clear();
        foreach (var m in _monsters.MonsterList) if (m.CanBeTargeted) _capsules.Add(MonsterCapsule(m));
        for (int i = 0; i < _party.MemberList.Count; i++) if (_party.MemberList[i].IsAlive) _capsules.Add(MemberCapsule(i));
    }

    public void OnPointerDown(int id, Vector2 px)
    {
        if (IsDrawing && _pointer != id) return;
        _owner = -1;
        if (!_service.CanDraw || !_view.HasFrame) return;
        RefreshCapsules();
        int picked = CommandPickMath.PickMember(_capsules, px, _rules.pickRadius * _view.Frame.Height);
        if (picked >= 0) _service.Select(picked);
        _owner = _commands.SelectedMember.CurrentValue;
        _pointer = id; _down = _point = px;
        if (IsDrawing) RefreshPreview();
    }

    public void OnPointerMoved(int id, Vector2 px)
    {
        if (!Active(id)) return;
        _point = px;
        RefreshPreview();
    }

    private bool Active(int id)
    {
        if (IsDrawing && (!_service.CanDraw || !_party.MemberList[_owner].IsAlive)) _owner = -1;
        return IsDrawing && _pointer == id;
    }

    public void OnPointerUp(int id, Vector2 px)
    {
        if (!Active(id)) return;
        var result = Resolve(_owner, _down, px, true, out var command, out _);
        if (result != CommandPreview.Cancel && result != CommandPreview.Tap && _service.TrySetCommand(_owner, command))
        {
            _marker = command;
            _markerTime = _rules.markerSeconds;
        }
        _owner = -1;
    }

    public CommandPreview Resolve(int owner, Vector2 down, Vector2 px, bool released, out MemberCommand command, out Vector2 end)
    {
        RefreshCapsules();
        bool overHud = RectTransformUtility.RectangleContainsScreenPoint(_top, px) ||
            RectTransformUtility.RectangleContainsScreenPoint(_bottom, px);
        var ally = _rules.ForAlly(_characters.Get(_party.MemberList[owner].CharacterId).Role);
        if (LabProfile.Free) ally = _service.FreeCanHeal(owner) ? CommandKind.Heal : CommandKind.Guard;
        var frame = _view.Frame;
        var preview = CommandPickMath.ResolveRelease(_capsules, down, px, frame.Height * _rules.minDragFraction,
            frame.Height * _rules.targetRadius, overHud, owner, ally, out int id);
        end = px; command = default;
        switch (preview)
        {
            case CommandPreview.Attack:
                if (LabProfile.Free && !_service.FreeCanAttack(owner)) return CommandPreview.Cancel;
                foreach (var m in _monsters.MonsterList)
                    if (m.Id == id)
                    {
                        command = new MemberCommand(CommandKind.Attack, monsterId: id, version: m.PlacementVersion);
                        end = MonsterCapsule(m).Foot; break;
                    }
                break;
            case CommandPreview.Heal:
            case CommandPreview.Guard:
                command = new MemberCommand(ally, ally: id);
                end = MemberCapsule(id).Foot;
                break;
            case CommandPreview.Move:
                var uv = new Vector2(px.x / (frame.Height * frame.Aspect), px.y / frame.Height);
                Vector3 hit;
                if (!(released && PerspectiveViewMath.TryTerrain(frame, uv, _terrain.Grid, out hit)) &&
                    !frame.TryPlane(uv, 0, out hit)) return CommandPreview.Cancel;
                var floor = CommandPickMath.ClampToZone(new Vector2(hit.x, hit.z) / _view.WorldScale, _service.FloorBounds);
                command = new MemberCommand(CommandKind.Move, floor);
                end = GroundScreenPoint(floor);
                break;
        }
        return preview;
    }

    private void RefreshPreview()
    {
        Preview = Resolve(_owner, _down, _point, false, out var command, out var end);
        PreviewMonsterId = Preview == CommandPreview.Attack ? command.TargetMonsterId : -1;
        LineEnd = end;
    }

    private Vector2? MarkerPoint(MemberCommand command)
    {
        if (!_service.TryTarget(command, out var floor)) return null;
        return command.Kind == CommandKind.Move ? GroundScreenPoint(floor) : (Vector2)_view.Frame.Project(Foot(floor));
    }

    private static CommandPreview ColorKind(CommandKind kind) => kind switch
    {
        CommandKind.Attack => CommandPreview.Attack, CommandKind.Heal => CommandPreview.Heal,
        CommandKind.Guard => CommandPreview.Guard, _ => CommandPreview.Move
    };

    public void LateTick()
    {
        Active(_pointer);
        if (!_line.isActiveAndEnabled || !_view.HasFrame) { _markerTime = 0; return; }
        if (IsDrawing) RefreshPreview();
        int selected = _commands.SelectedMember.CurrentValue;
        var command = selected >= 0 ? _commands[selected] : default;
        _markerTime -= Time.deltaTime;
        _line.UpdateUI(_view.Frame.Height, _rules.targetRadius, selected >= 0 ? MemberCapsule(selected).Foot : null,
            MarkerPoint(command), ColorKind(command.Kind), _markerTime > 0 ? MarkerPoint(_marker) : null, ColorKind(_marker.Kind),
            IsDrawing ? MemberCapsule(_owner).Foot : null, LineEnd, Preview);
    }
}
