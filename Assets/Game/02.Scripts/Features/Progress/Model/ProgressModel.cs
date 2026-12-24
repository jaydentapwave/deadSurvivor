using System;
using System.Linq;
using R3;

public sealed class ProgressModel : IDisposable
{
    private SaveData _data;
    private readonly ReactiveProperty<int> _soulStones = new(0);
    public ReadOnlyReactiveProperty<int> SoulStones => _soulStones;

    public System.Collections.Generic.IReadOnlyList<string> ClearedStageIdList => _data.clearedStageIdList;
    public HeroSaveData Hero(string id) => _data.heroes.First(hero => hero.characterId == id);
    public SaveData Snapshot() => _data.Copy();
    public System.Collections.Generic.IReadOnlyList<string> LastSquadIds => _data.lastSquadIdList;
    public System.Collections.Generic.IReadOnlyList<SavedItem> WaitingWeapons => _data.waitingWeapons;
    public int NextUid => _data.nextUid;

    internal void Adopt(SaveData data)
    {
        _data = data;
        _soulStones.Value = data.soulStones;
    }

    public void Dispose() => _soulStones.Dispose();
}
