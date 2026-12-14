using UnityEngine;
using UnityEngine.UIElements;

public class LoadingView
{
    const string HiddenClass = "loading--hidden";
    const long FadeMs = 450;

    static readonly string[] Tips =
    {
        "Grass hides you until you shoot or an enemy gets close.",
        "Shooting from the grass reveals you for a moment.",
        "Stay with your team: three fighters beat one.",
        "Walls and crates block bullets, use them as cover.",
        "First team to the kill limit wins. When time runs out, the higher score wins."
    };

    readonly VisualElement root;
    readonly VisualElement spinner;
    readonly VisualElement fill;
    readonly Label dotsLabel;
    readonly Label statusLabel;
    readonly Label tipLabel;

    float angle;
    int dots;

    public bool IsBlocking { get; private set; }

    public LoadingView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        spinner = container.Q<VisualElement>("spinner");
        fill = container.Q<VisualElement>("fill");
        dotsLabel = container.Q<Label>("dots");
        statusLabel = container.Q<Label>("status");
        tipLabel = container.Q<Label>("tip");

        root.schedule.Execute(Spin).Every(16);
        root.schedule.Execute(AnimateDots).Every(350);

        root.AddToClassList(HiddenClass);
        root.pickingMode = PickingMode.Ignore;
        root.style.display = DisplayStyle.None;
    }

    public void Show(string message)
    {
        IsBlocking = true;
        root.style.display = DisplayStyle.Flex;
        root.pickingMode = PickingMode.Position;
        root.RemoveFromClassList(HiddenClass);

        fill.style.width = new Length(0f, LengthUnit.Percent);
        statusLabel.text = message;
        tipLabel.text = Tips[Random.Range(0, Tips.Length)];
    }

    public void SetProgress(float progress, string message)
    {
        if (!IsBlocking) return;
        fill.style.width = new Length(Mathf.Clamp01(progress) * 100f, LengthUnit.Percent);
        statusLabel.text = message;
    }

    public void Hide()
    {
        if (!IsBlocking) return;

        IsBlocking = false;
        root.pickingMode = PickingMode.Ignore;
        root.AddToClassList(HiddenClass);
        root.schedule.Execute(() =>
        {
            if (!IsBlocking) root.style.display = DisplayStyle.None;
        }).StartingIn(FadeMs);
    }

    void Spin()
    {
        if (!IsBlocking) return;
        angle = (angle + 6f) % 360f;
        spinner.style.rotate = new Rotate(Angle.Degrees(angle));
    }

    void AnimateDots()
    {
        if (!IsBlocking) return;
        dots = (dots + 1) % 4;
        dotsLabel.text = new string('.', dots);
    }
}
