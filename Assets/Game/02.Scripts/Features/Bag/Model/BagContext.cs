using System;
using System.Collections.Generic;
using UnityEngine.UI;

public delegate bool ApplyBagItem(int uid, int rotation, BagTarget target, out BagFailReason reason);

public sealed class BagContext
{
    public BagModel Model { get; }
    public Func<int,string> CharacterId { get; }
    public Func<int,int> Level { get; }
    public Func<int,bool> CanChange { get; }
    public Func<int,IReadOnlyList<string>> Equipped { get; }
    public IReadOnlyList<UI_BagView> Views { get; }
    public UI_ItemInfoView Info { get; }
    public Button Cancel { get; }
    public ApplyBagItem Apply { get; }

    public BagContext(BagModel model, Func<int,string> id, Func<int,int> level, Func<int,bool> canChange,
        Func<int,IReadOnlyList<string>> equipped, IReadOnlyList<UI_BagView> views, UI_ItemInfoView info,
        Button cancel, ApplyBagItem apply)
    {
        Model = model;
        CharacterId = id;
        Level = level;
        CanChange = canChange;
        Equipped = equipped;
        Views = views;
        Info = info;
        Cancel = cancel;
        Apply = apply;
    }
}
