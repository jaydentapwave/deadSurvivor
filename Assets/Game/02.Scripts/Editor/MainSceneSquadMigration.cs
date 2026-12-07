using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static MainSceneHudUiMigration;
using Object = UnityEngine.Object;

public static class MainSceneSquadMigration
{
    [MenuItem("DeadSurvivor/Squad/Apply squad screen")]
    public static void Apply()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Edit Mode required");
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var prep = Object.FindAnyObjectByType<UI_PrepView>(FindObjectsInactive.Include);
        var root = Rect("SquadView", prep.transform.parent);
        if (!root.TryGetComponent<UI_SquadView>(out var view))
        {
            view = root.gameObject.AddComponent<UI_SquadView>();
            Build(root, view, prep);
        }
        Ref(Object.FindAnyObjectByType<GameSceneLifetimeScope>(), "squadView", view);
        root.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Main scene save failed");
    }

    private static void Build(RectTransform root, UI_SquadView view, UI_PrepView prep)
    {
        Stretch(root, Vector2.zero, Vector2.one);
        Art(root.gameObject.AddComponent<Image>(), "U1_panel_menu");
        Label("stage", 22, .03f,.84f,.16f,.97f);
        Label("enemies", 13, .17f,.84f,.69f,.97f);
        Label("recommended", 12, .70f,.84f,.97f,.97f);
        var cards = new UI_SquadMemberCardView[prep.BagViews.Count];
        var bags = new UI_BagView[cards.Length];
        var labels = new Text[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            float x = (i + .5f) / cards.Length;
            var button = StageButton("Card" + i, root, "", false);
            Frame(button.transform, x-.113f,.64f,x+.113f,.82f);
            var card = button.gameObject.AddComponent<UI_SquadMemberCardView>();
            Ref(card, "button", button);
            Ref(card, "label", button.GetComponentInChildren<Text>());
            Ref(card, "selectedArt", Sprite("U3_button_highlight"));
            Ref(card, "normalArt", Sprite("U3_button_normal"));
            cards[i] = card;
            labels[i] = StageLabel("BagLabel" + i, root, "", 12);
            Frame(labels[i].transform, x-.11f,.565f,x+.11f,.635f);
            var bag = Object.Instantiate(prep.BagViews[i], root, false);
            bag.name = "Bag" + i;
            var rect = (RectTransform)bag.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(x,.56f);
            rect.pivot = new Vector2(.5f,1);
            rect.anchoredPosition = Vector2.zero;
            bag.gameObject.AddComponent<CanvasGroup>();
            bags[i] = bag;
        }
        Refs(view,"cards",cards);
        Refs(view,"bags",bags);
        Refs(view,"bagLabels",labels);
        var info = Object.Instantiate(prep.ItemInfoView, root, false);
        Frame(info.transform,.025f,.022f,.50f,.25f);
        Ref(view,"info",info);
        Label("status",13,.52f,.162f,.74f,.245f);
        Button("cancel","선택 취소",.75f,.155f,.97f,.25f,false);
        Button("back","지도로",.52f,.022f,.73f,.145f,false);
        Button("depart","출전",.75f,.022f,.97f,.145f,true);

        void Label(string field,int size,float x,float y,float r,float t)
        {
            var label = StageLabel(field,root,"",size);
            Frame(label.transform,x,y,r,t);
            Ref(view,field,label);
        }
        void Button(string field,string text,float x,float y,float r,float t,bool primary)
        {
            var button = StageButton(field,root,text,primary);
            Frame(button.transform,x,y,r,t);
            Ref(view,field,button);
        }
    }
    private static void Frame(Transform rect,float x,float y,float r,float t) =>
        Stretch((RectTransform)rect,new Vector2(x,y),new Vector2(r,t));
}
