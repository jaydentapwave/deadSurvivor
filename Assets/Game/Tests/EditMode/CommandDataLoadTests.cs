using NUnit.Framework;

public class CommandDataLoadTests
{
    [Test] public void LoadActualCommandRules()
    {
        var r = new ResourceService().LoadJson<CommandRulesData>("Data/Command/command_rules");
        Assert.AreEqual(new[] {.065f,.065f,.04f,1.167f,.8f,3f,.9f,1f,1.5f,.6f},
            new[] {r.pickRadius,r.targetRadius,r.minDragFraction,r.memberPickHeight,r.monsterPickHeight,
                r.moveSpeed,r.engageRatio,r.fallbackEngageMeters,r.guardMeters,r.markerSeconds});
        Assert.AreEqual(CommandKind.Heal,r.ForAlly("사제"));
        Assert.AreEqual(CommandKind.Guard,r.ForAlly("전사"));
    }
}
