using UnityEngine;

public class LoadingScreen : MonoBehaviour
{
    const float FadeSpeed = 3f;
    const float ProgressSpeed = 2f;

    static readonly string[] Tips =
    {
        "Grass hides you until you shoot or an enemy gets close.",
        "Shooting from the grass reveals you for a moment.",
        "Stay with your team: three fighters beat one.",
        "Walls and crates block bullets, use them as cover.",
        "First team to the kill limit wins. When time runs out, the higher score wins."
    };

    static LoadingScreen instance;

    public static bool Blocking
    {
        get { return instance != null && instance.active; }
    }

    bool active;
    float alpha;
    float shownProgress;
    float targetProgress;
    string status = "";
    string tip = "";

    GUIStyle titleStyle;
    GUIStyle statusStyle;
    GUIStyle tipStyle;
    int styleHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    public static void Show(string message)
    {
        if (instance == null)
        {
            var go = new GameObject("LoadingScreen");
            instance = go.AddComponent<LoadingScreen>();
        }

        instance.active = true;
        instance.alpha = 1f;
        instance.shownProgress = 0f;
        instance.targetProgress = 0f;
        instance.status = message;
        instance.tip = Tips[Random.Range(0, Tips.Length)];
    }

    public static void SetProgress(float progress, string message)
    {
        if (!Blocking) return;
        instance.targetProgress = Mathf.Clamp01(progress);
        instance.status = message;
    }

    public static void Hide()
    {
        if (instance != null) instance.active = false;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, dt * ProgressSpeed);
        if (!active) alpha = Mathf.MoveTowards(alpha, 0f, dt * FadeSpeed);
    }

    void OnGUI()
    {
        if (alpha <= 0f) return;

        GUI.depth = -1000;
        EnsureStyles();

        float s = Screen.height / 720f;
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        FillRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.07f, 0.08f, 0.11f, 1f));

        int dots = Mathf.FloorToInt(Time.unscaledTime * 3f) % 4;
        Label(new Rect(cx - 300f * s, cy - 110f * s, 600f * s, 70f * s), "LOADING" + new string('.', dots), titleStyle);

        float barW = 420f * s;
        float barH = 10f * s;
        var track = new Rect(cx - barW * 0.5f, cy - 10f * s, barW, barH);
        FillRect(track, new Color(1f, 1f, 1f, 0.12f));
        FillRect(new Rect(track.x, track.y, barW * shownProgress, barH), new Color(0.98f, 0.69f, 0.5f, 1f));

        Label(new Rect(cx - 300f * s, cy + 14f * s, 600f * s, 36f * s), status, statusStyle);
        Label(new Rect(cx - 400f * s, Screen.height - 90f * s, 800f * s, 40f * s), tip, tipStyle);
    }

    void Label(Rect rect, string text, GUIStyle style)
    {
        Color previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(rect, text, style);
        GUI.color = previous;
    }

    void FillRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        color.a *= alpha;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    void EnsureStyles()
    {
        if (titleStyle != null && styleHeight == Screen.height) return;

        styleHeight = Screen.height;
        float s = Screen.height / 720f;
        titleStyle = Style(46f * s, FontStyle.Bold, Color.white);
        statusStyle = Style(20f * s, FontStyle.Normal, new Color(1f, 1f, 1f, 0.8f));
        tipStyle = Style(18f * s, FontStyle.Italic, new Color(1f, 1f, 1f, 0.6f));
    }

    static GUIStyle Style(float size, FontStyle fontStyle, Color color)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(size),
            fontStyle = fontStyle
        };
        style.normal.textColor = color;
        return style;
    }
}
