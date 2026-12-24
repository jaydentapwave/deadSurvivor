using NUnit.Framework;
using UnityEngine;
using System.Linq;

public sealed class PassiveCombatTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }
    private readonly Reload reload = new();
    private TestRunContext c;

    [SetUp]
    public void SetUp()
    {
        LabProfile.Switch(LabMode.Command, "stage_1_1", reload);
        c = new TestRunContext(files: new F15.ShopTestFiles());
        c.SetupParty(new[]{"sword"}, new[]{"shortbow"}, new[]{"firestaff"}, new[]{"relic"});
        c.Travel.ResetForStage();
    }

    [TearDown]
    public void TearDown()
    {
        LabProfile.Switch(LabMode.Main, null, reload);
        LabProfile.Returning = LabMode.Main;
        StageSelection.Clear();
    }

    private void Learn(int rank, params string[] ids)
    {
        foreach (string id in ids)
        {
            var row = c.ProgressService.Lab.PassivesByOrder.Single(p => p.id == id);
            c.Progress.Hero(row.characterId).passives.Add(new PassiveRank { id = id, rank = rank });
        }
        c.CombatService.BeginPassiveZone(c.ProgressService);
    }

    [TestCase("slime",1)]
    [TestCase("slime_chief",3)]
    public void CounterKillCreditsEnemyBeforeWaveCheck(string enemyId,int rank)
    {
        Learn(rank,"counter");
        var bruno = c.Passives.Owner("bruno");
        foreach (var state in c.CombatModel.MemberStateList) state.BasicAttackCooldown = 100;
        var monster = c.CreateMonster(700,enemyId,bruno.Position);
        monster.Hp = 1;
        c.MonsterModel.Add(monster);
        c.MonsterModel.SpawnedCount = c.MonsterModel.SpawnTarget = 1;
        c.PartyService.ApplyDamage(bruno,1,monster,IncomingHit.Contact);
        c.RunService.Step(c.RunRules.SimStep);
        Assert.AreEqual(1,c.RunModel.Kills.CurrentValue);
        Assert.AreEqual(monster.Data.Boss == null ? c.ShopRules.soulStonesPerKill : c.ShopRules.soulStonesPerBossKill,
            c.RunModel.RunSoulStones.CurrentValue);
        Assert.True(c.MonsterService.WaveCleared);
    }

    [TestCase(1,.05f)]
    [TestCase(3,.11f)]
    public void PrayerSurvivesWaveAndAbsorbsBeforeBag(int rank, float ratio)
    {
        Learn(rank,"protectionPrayer");
        var member = c.PartyModel.MemberList[0];
        var expected = member.MaxHp * ratio;
        c.CombatService.PrepareWave();
        Assert.AreEqual(expected,member.SkillShield,.001f);
        member.Shield = 5;
        c.PartyService.ApplyDamage(member,expected / (1 - member.Defense));
        Assert.AreEqual(0,member.SkillShield,.001f);
        Assert.AreEqual(5,member.Shield,.001f);
        c.CombatService.EndPassiveZone();
        Assert.True(c.PartyModel.MemberList.All(m => m.SkillShield == 0));
    }

    [TestCase(IncomingHit.Contact, true)]
    [TestCase(IncomingHit.Charge, true)]
    [TestCase(IncomingHit.Bomb, false)]
    [TestCase(IncomingHit.Shot, false)]
    public void CounterCanKillOnlyMeleeAttacker(IncomingHit kind,bool allowed)
    {
        Learn(1,"counter");
        var attacker = c.AddMonster(12,Vector2.zero,1);
        c.PartyService.ApplyDamage(c.Passives.Owner("bruno"),1,attacker,kind);
        Assert.AreEqual(allowed,c.CombatService.ResolveCounters());
        Assert.AreEqual(!allowed,attacker.IsAlive);
        Assert.False(c.CombatService.ResolveCounters());
    }

    [TestCase(1,8.4f,true)]
    [TestCase(1,8.8f,true)]
    [TestCase(1,8.81f,false)]
    [TestCase(3,9f,true)]
    [TestCase(3,9.6f,true)]
    [TestCase(3,9.61f,false)]
    public void SniperCommandsShareFireBoundary(int rank,float units,bool inside)
    {
        var lena = c.Passives.Owner("lena");
        lena.Position = Vector2.zero;
        Learn(rank,"sniperStance");
        c.Passives.Tick(2,null);
        float range = c.CombatRules.RangeUnit * units;
        if (units == 8.8f || units == 9.6f) range = c.Passives.Range(lena, 8 * c.CombatRules.RangeUnit);
        var enemy = c.AddMonster(3,Vector2.right * range);
        int index = c.PartyModel.MemberList.ToList().IndexOf(lena);
        Assert.True(c.Command.TrySetCommand(index,new MemberCommand(CommandKind.Attack,monsterId:enemy.Id,version:enemy.PlacementVersion)));
        Assert.AreEqual(inside,c.Command.IsEngaged(index));
        c.Command.Step(c.RunRules.SimStep);
        Assert.AreEqual(inside,lena.Position.Equals(Vector2.zero));
        c.CombatService.Step(0);
        Assert.AreEqual(inside,c.CombatModel.MemberStateList[index].PendingActionList.Count > 0);
        if (inside)
        {
            foreach (var member in c.PartyModel.MemberList) if (member != lena) member.Hp = 0;
            var before = enemy.Hp;
            c.StepCombat(45,c.RunRules.SimStep);
            Assert.Less(enemy.Hp,before);
        }
        else Assert.Zero(c.Passives.Sniper(lena));
    }

    [TestCase(1,.5f,.3f)]
    [TestCase(3,1f,.6f)]
    public void OnlyBoltHealingGeneratesOverflowOrFirstAid(int rank,float overflow,float aid)
    {
        Learn(rank,"firstAid","overflow");
        var target = c.PartyModel.MemberList[0];
        var bolt = c.Passives.Owner("bolt");
        target.Hp = target.MaxHp * .3f;
        float before = target.Hp;
        c.PartyService.Heal(target,1,bolt,HealSource.Basic);
        Assert.AreEqual(before + 1 + aid,target.Hp,.001f);
        target.Hp = target.MaxHp;
        c.PartyService.Heal(target,2);
        Assert.Zero(target.SkillShield);
        c.PartyService.Heal(target,2,bolt,HealSource.Shared);
        Assert.AreEqual(2 * overflow,target.SkillShield,.001f);
    }

    [TestCase(1, .12f,.1f,.2f)]
    [TestCase(3, .24f,.2f,.4f)]
    public void GuardAndIronWallUseEachRecipientsDefense(int rank,float reduction,float split,float shield)
    {
        Learn(rank,"ironWall","intercept","defiance");
        var bruno = c.Passives.Owner("bruno");
        var ally = c.Passives.Owner("mira");
        var hit = c.AddMonster(21,bruno.Position);
        c.AddMonster(22,bruno.Position);
        ally.Position = bruno.Position + Vector2.right * c.Passives.Radius("intercept");
        bruno.Hp = bruno.MaxHp * .3f;
        float before = bruno.Hp;
        c.PartyService.ApplyDamage(ally,10,hit,IncomingHit.Contact);
        Assert.AreEqual(before - 10 * split * (1-bruno.Defense) * (1-reduction),bruno.Hp,.001f);
        Assert.AreEqual(bruno.MaxHp * shield,bruno.SkillShield,.001f);
        ally.Position += Vector2.right;
        before = bruno.SkillShield;
        c.PartyService.ApplyDamage(ally,10,hit,IncomingHit.Contact);
        Assert.AreEqual(before,bruno.SkillShield);
    }

    [TestCase(0f)]
    [TestCase(.2f)]
    public void SurgeShortensThreeReservedIntervals(float initialCooldown)
    {
        Learn(1, "manaSurge");
        var mira = c.Passives.Owner("mira");
        var enemy = c.AddMonster(24, mira.Position + Vector2.right * 10, 100000);
        c.Command.TrySetCommand(2, new MemberCommand(CommandKind.Attack, monsterId: enemy.Id, version: enemy.PlacementVersion));
        var state = c.CombatModel.MemberStateList[2];
        state.BasicAttackCooldown = initialCooldown;
        for (int i = 0; i < 5; i++)
        {
            c.Passives.Fire(mira);
        }
        var periods = new System.Collections.Generic.List<float>();
        for (int i = 0; i < 300 && periods.Count < 5; i++)
        {
            bool preparing = state.AttackMotion.IsPreparing;
            c.CombatService.Step(1f / 30);
            if (preparing && !state.AttackMotion.IsPreparing)
            {
                periods.Add(state.AutoWeapons.Single().LastPeriod);
            }
        }
        Assert.AreEqual(5, periods.Count);
        CollectionAssert.AreEqual(new[] { periods[0], periods[0] / 2, periods[0] / 2, periods[0] / 2, periods[0] }, periods);
    }

    [Test]
    public void SeventhSpellUsesSurgeEvenOnTheSameHitFrame()
    {
        c.SetupParty(new[] { "sword" }, new[] { "shortbow" }, new[] { "wand", "firestaff" }, new[] { "relic" });
        Learn(1, "manaSurge");
        int owner = Focus("mira");
        var mira = c.Passives.Owner("mira");
        for (int i = 0; i < 5; i++)
        {
            c.Passives.Fire(mira);
        }
        c.AddMonster(24, Vector2.right * 10, 100000);
        HitFrame(owner);
        var weapons = c.CombatModel.MemberStateList[owner].AutoWeapons;
        Assert.AreEqual(1.3f, weapons[0].LastPeriod, .001f);
        Assert.AreEqual(.6f, weapons[1].LastPeriod, .001f);
        Assert.AreEqual(.5f, c.Passives.ReservePeriod(mira, 1));
        Assert.AreEqual(.5f, c.Passives.ReservePeriod(mira, 1));
        Assert.AreEqual(1f, c.Passives.ReservePeriod(mira, 1));
    }

    [TestCase(1,.1f,.2f,.2f,.08f,3)]
    [TestCase(3,.2f,.5f,.4f,.16f,5)]
    public void WeaponTriggersAndTimedBonuses(int rank,float buff,float weak,float haste,float shield,int swings)
    {
        Learn(rank,"battleCry","markPrey","weakSpot","huntMomentum","manaSurge","manaBarrier","blessing");
        var mira = c.Passives.Owner("mira");
        var lena = c.Passives.Owner("lena");
        var bruno = c.Passives.Owner("bruno");
        bruno.Hp = 1;
        var enemy = c.AddMonster(24,Vector2.zero,100);
        c.Passives.LostHealth(bruno);
        for (int i = 0; i < 6; i++)
        {
            c.Passives.Fire(mira);
        }
        Assert.AreEqual(bruno.MaxHp * shield,bruno.SkillShield,.001f);
        Assert.AreEqual(mira.MaxHp * shield,mira.SkillShield,.001f);
        for (int i = 0; i < swings; ++i)
        {
            Assert.AreEqual(.5f,c.Passives.ReservePeriod(mira,1));
            c.Passives.Fire(mira);
        }
        Assert.AreEqual(1,c.Passives.Period(mira,1));
        c.AddMonster(25, bruno.Position);
        c.AddMonster(26, bruno.Position);
        c.Passives.WeaponHit(bruno, enemy, 10);
        for (int i = 0; i < 3; i++)
        {
            c.Passives.WeaponHit(lena, enemy, 10);
        }
        lena.Hp -= 1;
        c.PartyService.Heal(lena,1,c.Passives.Owner("bolt"),HealSource.Basic);
        enemy.Hp = 40;
        Assert.AreEqual(1+buff*3+weak,c.Passives.Damage(lena,enemy,1),.001f);
        enemy.Hp = 40.01f;
        Assert.AreEqual(1+buff*3,c.Passives.Damage(lena,enemy,1),.001f);
        c.Passives.Kill(lena);
        Assert.AreEqual(1/(1+haste),c.Passives.Period(lena,1),.001f);
        c.Passives.Tick(5,null);
        Assert.AreEqual(1,c.Passives.Period(lena,1));
        Assert.AreEqual(1,c.Passives.Damage(lena,enemy,1));
    }

    [Test]
    public void BattleCryCountsTheEnemyKilledByTheTriggeringHit()
    {
        Learn(1, "battleCry");
        int owner = Focus("bruno");
        var bruno = c.Passives.Owner("bruno");
        var first = c.AddMonster(1, Vector2.right * 10, 1);
        var second = c.AddMonster(2, Vector2.left * 20, 1000);
        Assert.AreSame(bruno, MonsterTargetRule.Pick(first, c.PartyModel));
        Assert.AreSame(bruno, MonsterTargetRule.Pick(second, c.PartyModel));
        HitFrame(owner);
        Assert.False(first.IsAlive);
        Assert.AreEqual(1.1f, c.Passives.Damage(bruno, second, 1), .001f);
    }

    [TestCase(1,.6f)]
    [TestCase(3,1.2f)]
    public void BurnContinuesAfterCasterFallsAndStopsAtZoneEnd(int rank,float ratio)
    {
        Learn(rank,"burn");
        var enemy = c.AddMonster(23,Vector2.zero);
        var mira = c.Passives.Owner("mira");
        c.Passives.WeaponHit(mira,enemy,100);
        mira.Hp = 0;
        float total = 0;
        int ticks = 0;
        for (int i = 0; i < 100; ++i)
            c.Passives.Tick(1f/30, (target,power) => { total += power; ticks++; });
        Assert.AreEqual(3,ticks);
        Assert.AreEqual(100*ratio,total,.001f);
        c.CombatService.EndPassiveZone();
        c.Passives.Tick(3, (_,_) => Assert.Fail());
    }

    [TestCase(1,.8f)]
    [TestCase(3,1.6f)]
    public void FinalFlameKillsSecondButDoesNotReachThird(int rank,float ratio)
    {
        Learn(rank,"finalFlame");
        var mira = c.Passives.Owner("mira");
        foreach (var member in c.PartyModel.MemberList) if (member != mira) member.Hp = 0;
        mira.Position = Vector2.zero;
        float radius = c.Passives.Radius("finalFlame");
        var first = c.AddMonster(1,Vector2.right * 25,1);
        var second = c.AddMonster(2,first.Position + Vector2.right * (radius-.1f),1);
        var third = c.AddMonster(3,second.Position + Vector2.right * (radius-.1f),100);
        for (int i = 0; i < 60 && first.IsAlive; ++i) c.CombatService.Step(1f/30);
        Assert.False(first.IsAlive);
        Assert.False(second.IsAlive);
        Assert.AreEqual(100, third.Hp);
    }

    private int Focus(string id)
    {
        var owner = c.Passives.Owner(id);
        owner.Position = Vector2.zero;
        foreach (var state in c.CombatModel.MemberStateList) state.BasicAttackCooldown = 100;
        int index = c.PartyModel.MemberList.ToList().IndexOf(owner);
        c.CombatModel.MemberStateList[index].BasicAttackCooldown = 0;
        return index;
    }

    private void HitFrame(int index)
    {
        var state = c.CombatModel.MemberStateList[index];
        c.CombatService.Step(0);
        Assert.IsNotEmpty(state.PendingActionList);
        c.CombatService.Step(state.AttackMotion.HitSeconds);
    }

    [TestCase(1,1,5)]
    [TestCase(3,3,3)]
    public void ArrowsUseActualBasicShots(int rank,int extraTargets,int period)
    {
        Learn(rank,"splitArrow","piercingArrow");
        int owner = Focus("lena");
        c.AddMonster(1,Vector2.right * 300);
        for (int n = 1; n <= period; ++n)
        {
            HitFrame(owner);
            Assert.AreEqual(n % period == 0 ? 2 : 1,c.CombatModel.ProjectileList.Count);
            Assert.AreEqual(n % 3 == 0 ? extraTargets : 0,c.CombatModel.ProjectileList[0].Pierce);
            c.CombatService.ClearProjectiles();
            c.CombatModel.MemberStateList[owner].BasicAttackCooldown = 0;
        }
    }

    [TestCase(1,1f)]
    [TestCase(3,1.6f)]
    public void FourthSwingReachesBehind(int rank,float ratio)
    {
        Learn(rank,"sweepingStrike");
        int owner = Focus("bruno");
        var front = c.AddMonster(1,Vector2.right*20,1000);
        var back = c.AddMonster(2,Vector2.left*25,1000);
        float firstDamage = 0;
        for (int n = 1; n <= 4; ++n)
        {
            HitFrame(owner);
            if (n == 1) firstDamage = 1000-front.Hp;
            Assert.AreEqual(n == 4 ? 1000-firstDamage*ratio : 1000,back.Hp,.001f);
            c.CombatService.ClearProjectiles();
            c.CombatModel.MemberStateList[owner].BasicAttackCooldown = 0;
        }
    }

    [TestCase(1,.3f)]
    [TestCase(3,.6f)]
    public void EmberHitsOnlyWithinOneMeter(int rank,float ratio)
    {
        Learn(rank,"spreadingEmber");
        int owner = Focus("mira");
        var center = c.AddMonster(1,Vector2.right*20,1000);
        var near = c.AddMonster(2,center.Position+Vector2.up*(1/c.RunRules.UnitScale),1000);
        var far = c.AddMonster(3,near.Position+Vector2.up*.1f,1000);
        HitFrame(owner);
        c.CombatService.Step(.2f);
        Assert.Less(center.Hp,1000);
        Assert.AreEqual(1000-(1000-center.Hp)*ratio,near.Hp,.001f);
        Assert.AreEqual(1000,far.Hp);
    }

    [TestCase(1,.5f,.8f)]
    [TestCase(3,1f,1.6f)]
    public void RetributionConsumesCooldownWithoutCountingAsSharedHeal(int rank,float share,float damage)
    {
        Learn(rank,"sharedLight","retribution");
        int owner = Focus("bolt");
        var enemy = c.AddMonster(8,Vector2.right*20,1000);
        HitFrame(owner);
        c.CombatService.Step(.2f);
        Assert.AreEqual(1000-6*damage,enemy.Hp,.001f);
        Assert.Greater(c.CombatModel.MemberStateList[owner].BasicAttackCooldown,0);
        var primary = c.Passives.Owner("bruno");
        var other = c.Passives.Owner("mira");
        primary.Position = other.Position = Vector2.zero;
        primary.Hp = 1;
        other.Hp = other.MaxHp / 2;
        float before = other.Hp;
        for (int n=1;n<=3;n++)
        {
            c.CombatService.ClearProjectiles();
            c.CombatModel.MemberStateList[owner].BasicAttackCooldown = 0;
            HitFrame(owner);
            Assert.AreEqual(before + (n==3 ? 6*share : 0),other.Hp,.001f);
        }
    }

    [TestCase(1, .4f)]
    [TestCase(3, .8f)]
    public void ChainSpellHitsOneNeighbourOnThirdAttack(int rank, float ratio)
    {
        c.SetupPartyByRole("stormtome");
        Learn(rank, "chainSpell");
        int owner = Focus("mira");
        var state = c.CombatModel.MemberStateList[owner];
        var first = c.AddMonster(1, Vector2.right * 20, 1000);
        var second = c.AddMonster(2, Vector2.right * 50, 1000);
        c.Command.TrySetCommand(owner, new MemberCommand(CommandKind.Attack, monsterId: first.Id, version: first.PlacementVersion));
        for (int n = 1; n <= 3; ++n)
        {
            state.BasicAttackCooldown = 0;
            HitFrame(owner);
            c.CombatService.Step(.1f);
            Assert.AreEqual(n == 3 ? (1000 - first.Hp) / 3 * ratio : 0, 1000 - second.Hp, .001f);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void PauseAndSpeedUseSameCombatTime(bool doubleSpeed)
    {
        Learn(1,"sniperStance");
        var lena = c.Passives.Owner("lena");
        c.RunModel.SetPaused(true);
        c.RunService.AdvanceFrame(3);
        Assert.Zero(c.Passives.Sniper(lena));
        c.RunModel.SetPaused(false);
        if (doubleSpeed) c.RunService.ToggleSpeed();
        for (int i=0;i<(doubleSpeed?30:60);i++) c.RunService.AdvanceFrame(c.RunRules.SimStep);
        Assert.AreEqual(.1f,c.Passives.Sniper(lena),.001f);
    }

    [Test]
    public void AllCardsDescribeEveryOfferedRank()
    {
        var catalog = c.ProgressService.Lab;
        foreach (var skill in catalog.PassivesByOrder)
            for (int owned = 0; owned < 3; owned++)
            {
                string text = catalog.Effect(skill,owned);
                Assert.False(text.Contains("{"),skill.id);
                Assert.AreEqual(owned > 0,text.Contains("→"),skill.id);
            }
    }
}
