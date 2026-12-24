namespace Siren
{
    internal static class NetworkState
    {
        // These names are part of the wire format. Keep them stable across refactors.
        internal const string Aim = "siren.aim";
        internal const string Ambush = "siren.ambush";
        internal const string Awareness = "siren.awareness";
        internal const string Axis = "siren.axis";
        internal const string Bank = "siren.bank";
        internal const string SwimTow = "siren.swimTow";
        internal const string BankDuration = "siren.bankDuration";
        internal const string BankHaul = "siren.bankHaul";
        internal const string Call = "siren.call";
        internal const string Caught = "siren.caught";
        internal const string CaughtAt = "siren.caughtAt";
        internal const string Count = "siren.count";
        internal const string Cross = "siren.cross";
        internal const string CrossNext = "siren.crossNext";
        internal const string Cry = "siren.cry";
        internal const string Depth = "siren.depth";
        internal const string Dive = "siren.dive";
        internal const string Escape = "siren.escape";
        internal const string EscapedFrom = "siren.escapedFrom";
        internal const string Evade = "siren.evade";
        internal const string Finish = "siren.finish";
        internal const string Foe = "siren.foe";
        internal const string Hit = "siren.hit";
        internal const string Hull = "siren.hull";
        internal const string Kiss = "siren.kiss";
        internal const string LastRailSong = "siren.lastRailSong";
        internal const string LastRock = "siren.lastRock";
        internal const string LastWater = "siren.lastWater";
        internal const string Leech = "siren.leech";
        internal const string Left = "siren.left";
        internal const string LureFocus = "siren.lureFocus";
        internal const string NetGuard = "siren.netGuard";
        internal const string NetNext = "siren.netNext";
        internal const string Next = "siren.next";
        internal const string NoTail = "siren.noTail";
        internal const string Origin = "siren.origin";
        internal const string Out = "siren.out";
        internal const string Part = "siren.part";
        internal const string PartDir = "siren.partDir";
        internal const string Prey = "siren.prey";
        internal const string Provoker = "siren.provoker";
        internal const string LastSensed = "siren.lastSensed";
        internal const string Recover = "siren.recover";
        internal const string Retreat = "siren.retreat";
        internal const string Rider = "siren.rider";
        internal const string Right = "siren.right";
        internal const string RockNext = "siren.rockNext";
        internal const string Side = "siren.side";
        internal const string SnatchOut = "siren.snatchOut";
        internal const string SnatchRail = "siren.snatchRail";
        internal const string Song = "siren.song";
        internal const string Spent = "siren.spent";
        internal const string Start = "siren.start";
        internal const string State = "siren.state";
        internal const string Support = "siren.support";
        internal const string SweepDir = "siren.sweepDir";
        internal const string Swept = "siren.swept";
        internal const string SwipeContact = "siren.swipeContact";
        internal const string TailNext = "siren.tailNext";
        internal const string Target = "siren.target";
        internal const string Tow = "siren.tow";
        internal const string TugAt = "siren.tugAt";
        internal const string TugCast = "siren.tugCast";
        internal const string TugVictim = "siren.tugVictim";
        internal const string WailNext = "siren.wailNext";
        internal const string WindupRange = "siren.windupRange";
        internal const string YankNext = "siren.yankNext";
        internal const string YankTime = "siren.yankTime";

        internal static void SetAction(ZDO data, ActionId action, long startedAt)
        {
            data.Set(Start, startedAt);
            data.Set(State, (int)action);
        }
    }
}
