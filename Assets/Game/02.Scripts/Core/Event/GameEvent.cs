public static class GameEvent
{
    public struct ZoneTravelStarted { public string From, To; }
    public struct ZoneEntered { public string Zone; }

    public struct MonsterAttackEvent
    {
        public int MonsterId;
        public UnityEngine.Vector2 Direction;
    }

    public struct MemberAttackHitEvent
    {
        public int MemberIndex;
        public DQHitRecord Hit;
    }
    public struct MemberVisualResetEvent
    {
        public int MemberIndex;
        public string Reason;
    }

    public struct RunEndedEvent
    {
        public RunOutcome Outcome;
    }
}
