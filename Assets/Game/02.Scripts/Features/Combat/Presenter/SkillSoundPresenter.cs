using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 대원마다 준비·발사·명중·패시브에 한 채널씩 둔다. 동시 명중은 한 번만 들린다.
public sealed class SkillSoundPresenter : IInitializable, IDisposable
{
    internal enum Hero { Bruno, Lena, Mira, Bolt }
    internal enum Beat { Cast, Release, Impact, Passive }

    private static readonly string[] HeroNames = { "bruno", "lena", "mira", "bolt" };
    private static readonly string[] ClipNames = { "cast", "release", "impact" };
    private static readonly float[] Gains = { .19f, .31f, .28f, .095f };
    private static readonly double[] MinIntervals = { .045, .045, .085, .42 };
    private readonly CombatModel _combat;
    private readonly RunModel _run;
    private readonly StageData _stage;
    private readonly ResourceService _resources;
    private readonly Transform _parent;
    private readonly AudioClip[,] _clips = new AudioClip[4, 3];
    private readonly AudioSource[,] _voices = new AudioSource[4, 4];
    private readonly double[,] _nextAllowed = new double[4, 4];
    private readonly CompositeDisposable _subscriptions = new();
    private GameObject _root;

    public SkillSoundPresenter(CombatModel combat, RunModel run, StageData stage, ResourceService resources, Transform parent)
    {
        _combat = combat;
        _run = run;
        _stage = stage;
        _resources = resources;
        _parent = parent;
    }

    public void Initialize()
    {
        if (_stage.MapStageId != "stage_1_1")
        {
            return;
        }
        _root = new GameObject("SkillSound");
        _root.transform.SetParent(_parent, false);
        for (int hero = 0; hero < HeroNames.Length; hero++)
        {
            for (int beat = 0; beat < ClipNames.Length; beat++)
            {
                _clips[hero, beat] = _resources.LoadOptional<AudioClip>($"Audio/Skills/{HeroNames[hero]}_{ClipNames[beat]}");
            }
        }
        _combat.SkillCueAdded += OnSkillCueAdded;
        _run.Phase.Where(phase => phase != RunPhase.Battle).Subscribe(_ => StopAll()).AddTo(_subscriptions);
        _run.IsPaused.Where(paused => paused).Subscribe(_ => StopAll()).AddTo(_subscriptions);
    }

    private void OnSkillCueAdded(SkillCue cue)
    {
        if (_run.Phase.CurrentValue != RunPhase.Battle || _run.IsPaused.CurrentValue ||
            AudioListener.pause || AudioListener.volume <= 0 || !TryGetSound(cue, out var hero, out var beat, out var pitch, out var gain))
        {
            return;
        }
        int h = (int)hero;
        int b = (int)beat;
        var clip = _clips[h, beat == Beat.Passive ? (int)Beat.Impact : b];
        double now = AudioSettings.dspTime;
        if (clip == null || now < _nextAllowed[h, b])
        {
            return;
        }
        var voice = _voices[h, b];
        if (voice == null)
        {
            voice = _root.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            _voices[h, b] = voice;
        }
        voice.clip = clip;
        voice.pitch = pitch;
        voice.volume = Gains[b] * gain;
        voice.Play();
        _nextAllowed[h, b] = now + MinIntervals[b];
    }

    internal static bool TryGetSound(SkillCue cue, out Hero hero, out Beat beat, out float pitch, out float gain)
    {
        beat = cue.Kind switch
        {
            SkillCueKind.Cast => Beat.Cast,
            SkillCueKind.Release => Beat.Release,
            SkillCueKind.Passive => Beat.Passive,
            _ => Beat.Impact
        };
        (hero, pitch, gain) = cue.Id switch
        {
            "sword" => (Hero.Bruno, 1.06f, .88f),
            "axe" => (Hero.Bruno, .90f, .98f),
            "greatsword" => (Hero.Bruno, .78f, 1.06f),
            "spear" => (Hero.Bruno, 1.20f, .80f),
            "mace" => (Hero.Bruno, .85f, 1.02f),
            "shortbow" => (Hero.Lena, 1.10f, .85f),
            "crossbow" => (Hero.Lena, .85f, 1.01f),
            "longbow" => (Hero.Lena, .93f, .95f),
            "repeater" => (Hero.Lena, 1.19f, .79f),
            "throwingknife" => (Hero.Lena, 1.31f, .69f),
            "firestaff" => (Hero.Mira, .94f, .95f),
            "wand" => (Hero.Mira, 1.24f, .79f),
            "meteorstaff" => (Hero.Mira, .75f, 1.08f),
            "starorb" => (Hero.Mira, 1.13f, .88f),
            "stormtome" => (Hero.Mira, 1.03f, 1.00f),
            "relic" => (Hero.Bolt, 1.02f, .83f),
            "censer" => (Hero.Bolt, .91f, .91f),
            "chalice" => (Hero.Bolt, 1.13f, .78f),
            "harp" => (Hero.Bolt, 1.24f, .72f),
            "lighthammer" => (Hero.Bolt, .81f, 1.05f),
            "combo" or "bleed" or "siphon" or "haste" => (Hero.Bruno, .94f, .89f),
            "heavy" or "shock" or "execute" or "slaughter" => (Hero.Lena, 1.18f, .76f),
            "ignite" or "spread" or "detonate" or "blastRadius" => (Hero.Mira, 1.06f, .84f),
            "instinct" or "bash" or "counter" or "steel" => (Hero.Bolt, 1.14f, .78f),
            "sweepingStrike" or "intercept" or "ironWall" or "defiance" or "battleCry" => (Hero.Bruno, .94f, .89f),
            "piercingArrow" or "splitArrow" or "weakSpot" or "markPrey" or "huntMomentum" or "sniperStance" => (Hero.Lena, 1.18f, .76f),
            "spreadingEmber" or "burn" or "finalFlame" or "chainSpell" or "manaSurge" or "manaBarrier" => (Hero.Mira, 1.06f, .84f),
            "sharedLight" or "firstAid" or "retribution" or "overflow" or "blessing" or "protectionPrayer" => (Hero.Bolt, 1.14f, .78f),
            _ => (default(Hero), 0f, 0f)
        };
        // 도발 표식은 발사음과 동시에 대상마다 붙는다.
        return pitch > 0 && cue.Kind != SkillCueKind.Taunt;
    }

    private void StopAll()
    {
        Array.Clear(_nextAllowed, 0, _nextAllowed.Length);
        foreach (var voice in _voices)
        {
            if (voice != null)
            {
                voice.Stop();
            }
        }
    }

    public void Dispose()
    {
        _combat.SkillCueAdded -= OnSkillCueAdded;
        _subscriptions.Dispose();
        if (_root != null)
        {
            StopAll();
            UnityEngine.Object.Destroy(_root);
        }
    }
}
