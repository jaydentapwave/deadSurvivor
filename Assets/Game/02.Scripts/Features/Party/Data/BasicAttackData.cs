using System;
using UnityEngine;

[Serializable]
public class BasicAttackData
{
    [SerializeField] private string mode;
    [SerializeField] private float power;
    [SerializeField] private float interval;
    [SerializeField] private float range;
    [SerializeField] private bool taunt;
    [SerializeField] private string effect;

    public BasicAttackData WithWeapon(float strength, float period, float distance, string key, string mode = null, bool? taunt = null) =>
        new BasicAttackData { mode = mode ?? this.mode, taunt = taunt ?? this.taunt, power = strength,
            interval = period, range = distance, effect = key };

    public string Mode => mode;
    public float Power => power;
    public float Interval => interval;
    public float Range => range;
    public bool Taunt => taunt;
    public string Effect => effect;
}
