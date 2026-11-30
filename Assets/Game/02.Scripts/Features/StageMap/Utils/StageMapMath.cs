using System.Collections.Generic;
using System.Linq;

public static class StageMapMath
{
    public static StageMapSlotState[] ResolveStates(IReadOnlyList<string> ids, ISet<string> cleared)
    {
        var states = new StageMapSlotState[ids.Count];
        for (int i = 0; i < ids.Count; i++)
        {
            if (cleared.Contains(ids[i])) states[i] = StageMapSlotState.Cleared;
            else if (i == 0 || states[i - 1] == StageMapSlotState.Cleared) states[i] = StageMapSlotState.Open;
            else states[i] = StageMapSlotState.Locked;
        }
        return states;
    }

    public static string DefaultSelection(IEnumerable<StageMapSlot> slots) =>
        slots.LastOrDefault(slot => slot.CanDepart)?.Id;
}
