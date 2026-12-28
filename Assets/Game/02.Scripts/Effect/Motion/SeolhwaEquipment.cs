using System.Collections.Generic;
using UnityEngine;

// 기존 전투 슬롯을 읽기만 한다. 판정이 발생한 프레임에 보조 무기를 한 번 휘두른다.
public sealed class SeolhwaEquipment
{
    private SeolhwaMotionLibrary _art;
    private readonly MemberView _view;
    private readonly SpriteRenderer _support;
    private MemberMotionSet _current;
    private BattleItemSlot _second;
    private int _seenHits;
    private float _swing;
    private MemberCombatState _floatingState;
    private ViewRulesData _projection;
    private Vector2 _floor;
    private readonly List<FloatingWeapon> _floatingList = new();

    public SeolhwaEquipment(MemberView view, SeolhwaMotionLibrary art)
    {
        _view = view;
        _art = art;
        var body = view.BodyRenderer;
        var child = new GameObject("SupportWeapon") { layer = body.gameObject.layer };
        child.transform.SetParent(body.transform, false);
        _support = child.AddComponent<SpriteRenderer>();
        _support.sharedMaterial = body.sharedMaterial;
        _support.enabled = false;
    }

    public void Bind(SeolhwaMotionLibrary art)
    {
        Reset();
        _art = art;
    }

    public void Reset()
    {
        _floatingState = null;
        foreach (var weapon in _floatingList)
        {
            weapon.Hide();
        }
        _art = null;
        _current = null;
        _second = null;
        _support.enabled = false;
        _support.sprite = null;
        _swing = 0f;
    }

    public void Equip(MemberCombatState state, bool floating = false, ViewRulesData projection = null, Vector2 floor = default)
    {
        if (_art == null)
        {
            return;
        }
        _projection = projection;
        _floor = floor;
        _floatingState = floating && state.AutoWeapons.Count > 0 ? state : null;
        var slots = floating ? state.AutoWeapons : state.SkillSlotList;
        var id = slots.Count == 0 ? null : (floating ? state.DisplayWeapon(0) : slots[0]).Item.Id;
        var motions = _art.Motions(id);
        if (_current != motions)
        {
            _current = motions;
            _view.InitializeLayers(motions);
            _view.WeaponRenderer.sharedMaterial = _view.BodyRenderer.sharedMaterial;
        }
        _view.SetHeldWeapon(id, floating ? _art.Weapon(id) : _art.Weapon(id) ?? motions.DefaultWeapon);

        // 본 게임의 두 번째 스킬 무기는 기존 연출을 유지한다.
        var second = _floatingState == null && slots.Count > 1 ? slots[1] : null;
        if (_second != second)
        {
            _second = second;
            _support.sprite = second == null ? null : _art.Weapon(second.Item.Id);
            _seenHits = second?.SkillHitCount ?? 0;
            _swing = 0f;
        }
    }

    public void Show(float clock, float delta)
    {
        int count = _floatingState == null || _view.IsDowned ? 0 : _floatingState.AutoWeapons.Count - 1;
        while (_floatingList.Count < count)
        {
            _floatingList.Add(new FloatingWeapon(_view.BodyRenderer, _floatingList.Count));
        }
        for (int i = 0; i < _floatingList.Count; i++)
        {
            if (i < count)
            {
                _floatingList[i].Show(_floatingState, _art, _view.Facing.IsFlipped, clock, _projection, _floor);
            }
            else
            {
                _floatingList[i].Hide();
            }
        }

        _support.enabled = _second != null && _support.sprite != null && !_view.IsDowned;
        if (!_support.enabled)
        {
            _swing = 0f;
            return;
        }
        _swing = Mathf.Max(0f, _swing - Mathf.Max(0f, delta) / .26f);
        if (_seenHits != _second.SkillHitCount)
        {
            _swing = 1f;
            _seenHits = _second.SkillHitCount;
        }
        var sign = _view.Facing.IsFlipped ? -1f : 1f;
        var body = _view.BodyRenderer;
        _support.sortingLayerID = body.sortingLayerID;
        _support.sortingOrder = body.sortingOrder - 1;
        var pivot = _support.transform;
        var wave = Mathf.Sin(clock * 3f);
        pivot.localPosition = new Vector3(sign * (-.94f + .09f * _swing), .83f + wave * .07f + .14f * _swing, 0f);
        pivot.localRotation = Quaternion.Euler(0, 0, sign * (21f + wave * 7f - 80f * _swing));
        pivot.localScale = new Vector3(sign * .58f, .58f, 1f);
    }
}
