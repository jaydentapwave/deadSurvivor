using System;
using UnityEngine;

[Serializable]
public class SkillData
{
    [SerializeField] private string name;
    [SerializeField] private float powerScale;
    [SerializeField] private float cooldown;
    [SerializeField] private float rangeScale = 1f;
    [SerializeField] private float halfAngle;
    [SerializeField] private int extraShots;
    [SerializeField] private int pierce;
    [SerializeField] private int chain;
    [SerializeField] private float radiusScale = 1f;
    [SerializeField] private bool taunt;
    [SerializeField] private float tauntRadius;

    internal void SetName(string value) => name = value;
    public string Name => name;
    public float PowerScale => powerScale;
    public float Cooldown => cooldown;
    public float RangeScale => rangeScale;
    public float HalfAngle => halfAngle;
    public int ExtraShots => extraShots;
    public int Pierce => pierce;
    public int Chain => chain;
    public float RadiusScale => radiusScale;
    public bool Taunt => taunt;
    public float TauntRadius => tauntRadius;
}
