using UnityEngine;
using UnityEngine.UI;

// 씬의 기존 Text와 시험판에서 만드는 Text에 같은 글꼴을 사용한다.
// 제목은 주아, 설명과 수치는 LINE Seed KR의 원래 굵기 두 가지다.
internal static class UiTypography
{
    private static readonly ResourceService Resources = new();
    private static Font _body;
    private static Font _strong;
    private static Font _display;

    public static string FontLicenses => Resources.Load<TextAsset>("Fonts/FontLicenses").text;
    public static Font Body => Get(ref _body, "Fonts/LINESeedKR-Rg");
    public static Font Strong => Get(ref _strong, "Fonts/LINESeedKR-Bd");
    public static Font Display => Get(ref _display, "Fonts/Jua-Regular");

    private static Font Get(ref Font cached, string path)
    {
        if (cached == null) cached = Resources.Load<Font>(path);
        return cached;
    }

    // 화면 전환 때마다 다시 탐색하지 않고 비활성 화면까지 초기화 시 한 번 적용한다.
    public static void Apply(GameObject screen)
    {
        foreach (var label in screen.GetComponentsInChildren<Text>(true))
        {
            if (label.name == "Title" || label.name == "Outcome")
                label.font = Display;
            else if (label.transform.parent.TryGetComponent<Button>(out _))
                label.font = Strong;
            else
                label.font = Body;
        }
    }
}
