using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class UIDevController : MonoBehaviour
{
    public VisualTreeAsset loadingTree;
    public StyleSheet loadingStyle;

    LoadingView loading;
    Coroutine simulation;

    public static void Configure(PanelSettings settings)
    {
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1920, 1080);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = 0.5f;
    }

    void Start()
    {
        var document = GetComponent<UIDocument>();
        if (document.panelSettings == null)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            Configure(settings);
            document.panelSettings = settings;
        }

        VisualElement root = document.rootVisualElement;
        root.StretchToParentSize();
        root.style.flexGrow = 1;
        if (loadingStyle != null) root.styleSheets.Add(loadingStyle);

        TemplateContainer loadingElement = loadingTree.Instantiate();
        loadingElement.StretchToParentSize();
        loadingElement.pickingMode = PickingMode.Ignore;
        root.Add(loadingElement);
        loading = new LoadingView(loadingElement);

        root.Add(BuildDevPanel());
        Simulate();
    }

    void Simulate()
    {
        if (simulation != null) StopCoroutine(simulation);
        simulation = StartCoroutine(SimulateRoutine());
    }

    IEnumerator SimulateRoutine()
    {
        loading.Show("Preparing");
        yield return new WaitForSecondsRealtime(0.6f);

        loading.SetProgress(0.1f, "Generating map");
        yield return new WaitForSecondsRealtime(0.7f);
        loading.SetProgress(0.35f, "Building level");
        yield return new WaitForSecondsRealtime(0.7f);
        loading.SetProgress(0.65f, "Preparing navigation");
        yield return new WaitForSecondsRealtime(0.7f);
        loading.SetProgress(0.85f, "Spawning fighters");
        yield return new WaitForSecondsRealtime(0.7f);
        loading.SetProgress(1f, "Ready");
        yield return new WaitForSecondsRealtime(0.6f);

        loading.Hide();
        simulation = null;
    }

    VisualElement BuildDevPanel()
    {
        var panel = new VisualElement();
        panel.style.position = Position.Absolute;
        panel.style.left = 16;
        panel.style.bottom = 16;
        panel.style.flexDirection = FlexDirection.Row;
        panel.style.paddingLeft = 8;
        panel.style.paddingRight = 8;
        panel.style.paddingTop = 8;
        panel.style.paddingBottom = 8;
        panel.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);

        panel.Add(MakeButton("Simulate loading", Simulate));
        panel.Add(MakeButton("Show", () =>
        {
            if (simulation != null) StopCoroutine(simulation);
            simulation = null;
            loading.Show("Preparing");
        }));
        panel.Add(MakeButton("Hide", () =>
        {
            if (simulation != null) StopCoroutine(simulation);
            simulation = null;
            loading.Hide();
        }));
        return panel;
    }

    static Button MakeButton(string text, System.Action onClick)
    {
        var button = new Button(onClick) { text = text };
        button.style.fontSize = 18;
        button.style.marginLeft = 4;
        button.style.marginRight = 4;
        return button;
    }
}
