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

    public static int RevealedRegionCount(IReadOnlyList<int> firstSlotIndices, IReadOnlyList<StageMapSlotState> states)
    {
        for (int i = 1; i < firstSlotIndices.Count; i++)
        {
            if (states[firstSlotIndices[i]] == StageMapSlotState.Locked)
            {
                return i;
            }
        }
        return firstSlotIndices.Count;
    }

    public static string DefaultSelection(IEnumerable<StageMapSlot> slots) =>
        slots.LastOrDefault(slot => slot.CanDepart)?.Id ?? slots.LastOrDefault(slot => slot.State != StageMapSlotState.Locked)?.Id;
}
