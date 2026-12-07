using System.Collections.Generic;

public static class ItemLevelMath
{
    public static void AddDuplicate(BagItem item, int purchasedGrade, IReadOnlyList<GradeData> grades)
    {
        long exp = (long)item.Exp + grades[purchasedGrade].DupExp;
        int last = grades.Count - 1;
        while (item.Grade < last && exp >= grades[item.Grade].ExpToNext)
        {
            exp -= grades[item.Grade].ExpToNext;
            item.Grade++;
        }

        item.Exp = item.Grade == last ? 0 : (int)exp;
    }
}
