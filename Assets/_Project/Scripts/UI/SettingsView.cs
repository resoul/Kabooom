using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

public class SettingsView
{
    enum RebindTarget
    {
        None,
        Up,
        Down,
        Left,
        Right,
        Fire,
        Super
    }

    sealed class DraggableControl
    {
        readonly VisualElement el;
        readonly Action<Vector2> onMoved;
        Vector2 offset;
        int activePointer = -1;
        Vector2 lastPos;

        public DraggableControl(VisualElement el, Action<Vector2> onMoved)
        {
            this.el = el;
            this.onMoved = onMoved;
            el.RegisterCallback<PointerDownEvent>(OnDown);
            el.RegisterCallback<PointerMoveEvent>(OnMove);
            el.RegisterCallback<PointerUpEvent>(OnUp);
            el.RegisterCallback<PointerCancelEvent>(OnUp);
        }

        public void SetOffset(Vector2 o, float scale)
        {
            offset = o;
            el.style.translate = new Translate(o.x, o.y);
            el.style.scale = new Scale(new Vector3(scale, scale, 1f));
        }

        void OnDown(PointerDownEvent evt)
        {
            if (activePointer != -1) return;
            activePointer = evt.pointerId;
            lastPos = evt.position;
            el.CapturePointer(activePointer);
            evt.StopPropagation();
        }

        void OnMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Vector2 delta = (Vector2)evt.position - lastPos;
            lastPos = evt.position;
            offset += delta;
            el.style.translate = new Translate(offset.x, offset.y);
            onMoved?.Invoke(offset);
            evt.StopPropagation();
        }

        void OnUp(EventBase evt)
        {
            if (activePointer == -1) return;
            if (el.HasPointerCapture(activePointer))
                el.ReleasePointer(activePointer);
            activePointer = -1;
        }
    }

    static readonly Key[] PollKeys =
    {
        Key.W, Key.A, Key.S, Key.D, Key.Q, Key.E, Key.R, Key.F, Key.G, Key.C, Key.V, Key.X, Key.Z,
        Key.Space, Key.LeftShift, Key.RightShift, Key.Tab,
        Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow,
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4
    };

    readonly VisualElement root;
    readonly Button[] tabButtons;
    readonly VisualElement[] tabPanels;

    readonly Toggle musicToggle;
    readonly Slider musicSlider;
    readonly Label musicVal;
    readonly Slider masterSlider;
    readonly Label masterVal;
    readonly Toggle autoFlipToggle;
    readonly Toggle vibrationToggle;
    readonly Slider stickScaleSlider;
    readonly Label stickScaleVal;
    readonly DropdownField graphicsQuality;
    readonly DropdownField fpsLimit;
    readonly Label activeGraphicsQuality;

    static readonly int[] FrameLimits = { -1, 30, 60, 120 };
    readonly Toggle shadowsToggle;
    readonly Toggle powerSavingToggle;

    readonly Button bindUp;
    readonly Button bindDown;
    readonly Button bindLeft;
    readonly Button bindRight;
    readonly Button bindFire;
    readonly Button bindSuper;

    readonly VisualElement layoutEditor;
    readonly DraggableControl dragMove;
    readonly DraggableControl dragAtk;
    readonly DraggableControl dragSuper;

    RebindTarget waitingTarget = RebindTarget.None;

    public bool IsWaitingForKey => waitingTarget != RebindTarget.None;

    public event Action CloseClicked;
    public event Action<bool> MusicEnabledChanged;
    public event Action<float> MusicVolumeChanged;
    public event Action<float> MasterVolumeChanged;
    public event Action<bool> AutoFlipChanged;
    public event Action TouchLayoutChanged;
    public event Action<string> GraphicsQualityChanged;
    public event Action ResetGraphicsClicked;
    public event Action<bool> PowerSavingChanged;

    public SettingsView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");

        tabButtons = new[]
        {
            container.Q<Button>("tab-audio"),
            container.Q<Button>("tab-controls"),
            container.Q<Button>("tab-gameplay"),
            container.Q<Button>("tab-graphics")
        };
        tabPanels = new[]
        {
            container.Q<VisualElement>("panel-audio"),
            container.Q<VisualElement>("panel-controls"),
            container.Q<VisualElement>("panel-gameplay"),
            container.Q<VisualElement>("panel-graphics")
        };

        for (int i = 0; i < tabButtons.Length; i++)
        {
            int idx = i;
            if (tabButtons[i] != null)
                tabButtons[i].clicked += () => SelectTab(idx);
        }

        musicToggle = container.Q<Toggle>("music-toggle");
        musicSlider = container.Q<Slider>("music-slider");
        musicVal = container.Q<Label>("music-val");
        masterSlider = container.Q<Slider>("master-slider");
        masterVal = container.Q<Label>("master-val");
        autoFlipToggle = container.Q<Toggle>("autoflip-toggle");
        vibrationToggle = container.Q<Toggle>("vibration-toggle");
        stickScaleSlider = container.Q<Slider>("stick-scale-slider");
        stickScaleVal = container.Q<Label>("stick-scale-val");
        graphicsQuality = container.Q<DropdownField>("graphics-quality");
        fpsLimit = container.Q<DropdownField>("fps-limit");
        activeGraphicsQuality = container.Q<Label>("active-graphics-quality");
        shadowsToggle = container.Q<Toggle>("shadows-toggle");
        powerSavingToggle = container.Q<Toggle>("power-saving-toggle");

        bindUp = container.Q<Button>("bind-up");
        bindDown = container.Q<Button>("bind-down");
        bindLeft = container.Q<Button>("bind-left");
        bindRight = container.Q<Button>("bind-right");
        bindFire = container.Q<Button>("bind-fire");
        bindSuper = container.Q<Button>("bind-super");

        layoutEditor = container.Q<VisualElement>("layout-editor");
        dragMove = new DraggableControl(container.Q<VisualElement>("edit-move"), o => GameSettings.MoveStickOffset = o);
        dragAtk = new DraggableControl(container.Q<VisualElement>("edit-atk"), o => GameSettings.AttackStickOffset = o);
        dragSuper = new DraggableControl(container.Q<VisualElement>("edit-super"), o => GameSettings.SuperButtonOffset = o);

        container.Q<Button>("close-btn").clicked += () =>
        {
            waitingTarget = RebindTarget.None;
            RefreshKeyLabels();
            CloseClicked?.Invoke();
        };

        musicToggle.RegisterValueChangedCallback(evt => MusicEnabledChanged?.Invoke(evt.newValue));
        musicSlider.RegisterValueChangedCallback(evt =>
        {
            UpdatePercent(musicVal, evt.newValue);
            MusicVolumeChanged?.Invoke(evt.newValue);
        });
        masterSlider.RegisterValueChangedCallback(evt =>
        {
            UpdatePercent(masterVal, evt.newValue);
            MasterVolumeChanged?.Invoke(evt.newValue);
        });
        autoFlipToggle.RegisterValueChangedCallback(evt => AutoFlipChanged?.Invoke(evt.newValue));
        vibrationToggle.RegisterValueChangedCallback(evt => GameSettings.DamageVibration = evt.newValue);

        graphicsQuality.choices = new List<string> { "Auto" };
        graphicsQuality.choices.AddRange(QualitySettings.names);
        graphicsQuality.RegisterValueChangedCallback(evt =>
            GraphicsQualityChanged?.Invoke(evt.newValue == "Auto" ? "" : evt.newValue));

        fpsLimit.choices = new List<string> { "Platform default", "30 FPS", "60 FPS", "120 FPS" };
        fpsLimit.RegisterValueChangedCallback(evt =>
        {
            int index = fpsLimit.choices.IndexOf(evt.newValue);
            if (index >= 0)
                GraphicsPreferences.SetFrameLimit(FrameLimits[index]);
        });
        shadowsToggle.RegisterValueChangedCallback(evt => GraphicsPreferences.SetShadows(evt.newValue));
        powerSavingToggle.RegisterValueChangedCallback(evt => PowerSavingChanged?.Invoke(evt.newValue));
        container.Q<Button>("reset-graphics-btn").clicked += () => ResetGraphicsClicked?.Invoke();

        if (stickScaleSlider != null)
        {
            stickScaleSlider.RegisterValueChangedCallback(evt =>
            {
                GameSettings.StickScale = evt.newValue;
                UpdatePercent(stickScaleVal, evt.newValue);
                RefreshEditorOffsets();
                TouchLayoutChanged?.Invoke();
            });
        }

        bindUp.clicked += () => BeginRebind(RebindTarget.Up);
        bindDown.clicked += () => BeginRebind(RebindTarget.Down);
        bindLeft.clicked += () => BeginRebind(RebindTarget.Left);
        bindRight.clicked += () => BeginRebind(RebindTarget.Right);
        bindFire.clicked += () => BeginRebind(RebindTarget.Fire);
        bindSuper.clicked += () => BeginRebind(RebindTarget.Super);

        container.Q<Button>("edit-layout-btn").clicked += OpenLayoutEditor;
        container.Q<Button>("reset-layout-btn").clicked += () =>
        {
            GameSettings.ResetTouchLayout();
            stickScaleSlider?.SetValueWithoutNotify(GameSettings.StickScale);
            UpdatePercent(stickScaleVal, GameSettings.StickScale);
            RefreshEditorOffsets();
            TouchLayoutChanged?.Invoke();
        };
        container.Q<Button>("layout-done-btn").clicked += CloseLayoutEditor;
        container.Q<Button>("layout-reset-btn").clicked += () =>
        {
            GameSettings.ResetTouchLayout();
            stickScaleSlider?.SetValueWithoutNotify(GameSettings.StickScale);
            UpdatePercent(stickScaleVal, GameSettings.StickScale);
            RefreshEditorOffsets();
            TouchLayoutChanged?.Invoke();
        };

        SelectTab(0);
        SetVisible(false);
    }

    void SelectTab(int index)
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            bool active = i == index;
            tabButtons[i]?.EnableInClassList("tab-btn--active", active);
            if (tabPanels[i] != null)
                tabPanels[i].style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    public void Open()
    {
        waitingTarget = RebindTarget.None;
        musicToggle.SetValueWithoutNotify(GameSettings.MusicEnabled);
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        UpdatePercent(musicVal, GameSettings.MusicVolume);
        masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        UpdatePercent(masterVal, GameSettings.MasterVolume);
        autoFlipToggle.SetValueWithoutNotify(GameSettings.AutoFlipCamera);
        vibrationToggle.SetValueWithoutNotify(GameSettings.DamageVibration);
        if (stickScaleSlider != null)
        {
            stickScaleSlider.SetValueWithoutNotify(GameSettings.StickScale);
            UpdatePercent(stickScaleVal, GameSettings.StickScale);
        }
        RefreshGraphics();
        RefreshKeyLabels();
        CloseLayoutEditor();
        SelectTab(0);
        SetVisible(true);
    }

    public void ShowGraphicsTab() => SelectTab(3);

    public void RefreshGraphics()
    {
        string manual = GraphicsPreferences.ManualQuality;
        bool automatic = !graphicsQuality.choices.Contains(manual);
        graphicsQuality.SetValueWithoutNotify(automatic ? "Auto" : manual);
        activeGraphicsQuality.text = $"Active profile · {QualitySettings.names[QualitySettings.GetQualityLevel()]}";
        activeGraphicsQuality.style.display = automatic ? DisplayStyle.Flex : DisplayStyle.None;
        bool powerSaving = GraphicsPreferences.PowerSavingEnabled;
        powerSavingToggle.SetValueWithoutNotify(powerSaving);
        fpsLimit.SetValueWithoutNotify(fpsLimit.choices[Array.IndexOf(FrameLimits, GraphicsPreferences.EffectiveFrameLimit)]);
        fpsLimit.SetEnabled(!powerSaving);
        shadowsToggle.SetValueWithoutNotify(GraphicsPreferences.ShadowsEnabled);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void TryPollKeyRebind()
    {
        if (waitingTarget == RebindTarget.None) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            waitingTarget = RebindTarget.None;
            RefreshKeyLabels();
            return;
        }

        for (int i = 0; i < PollKeys.Length; i++)
        {
            Key k = PollKeys[i];
            KeyControl ctrl = kb[k];
            if (ctrl != null && ctrl.wasPressedThisFrame)
            {
                AssignKey(waitingTarget, k);
                waitingTarget = RebindTarget.None;
                RefreshKeyLabels();
                return;
            }
        }
    }

    void BeginRebind(RebindTarget target)
    {
        waitingTarget = target;
        RefreshKeyLabels();
    }

    void AssignKey(RebindTarget target, Key key)
    {
        switch (target)
        {
            case RebindTarget.Up: GameSettings.KeyUp = key; break;
            case RebindTarget.Down: GameSettings.KeyDown = key; break;
            case RebindTarget.Left: GameSettings.KeyLeft = key; break;
            case RebindTarget.Right: GameSettings.KeyRight = key; break;
            case RebindTarget.Fire: GameSettings.KeyFire = key; break;
            case RebindTarget.Super: GameSettings.KeySuper = key; break;
        }
    }

    void RefreshKeyLabels()
    {
        SetBindLabel(bindUp, RebindTarget.Up, GameSettings.KeyUp);
        SetBindLabel(bindDown, RebindTarget.Down, GameSettings.KeyDown);
        SetBindLabel(bindLeft, RebindTarget.Left, GameSettings.KeyLeft);
        SetBindLabel(bindRight, RebindTarget.Right, GameSettings.KeyRight);
        SetBindLabel(bindFire, RebindTarget.Fire, GameSettings.KeyFire);
        SetBindLabel(bindSuper, RebindTarget.Super, GameSettings.KeySuper);
    }

    void SetBindLabel(Button btn, RebindTarget target, Key key)
    {
        if (btn == null) return;
        bool waiting = waitingTarget == target;
        btn.text = waiting ? "PRESS KEY..." : FormatKey(key);
        btn.EnableInClassList("bind-btn--waiting", waiting);
    }

    static string FormatKey(Key k)
    {
        switch (k)
        {
            case Key.UpArrow: return "Up";
            case Key.DownArrow: return "Down";
            case Key.LeftArrow: return "Left";
            case Key.RightArrow: return "Right";
            case Key.LeftShift: return "L-Shift";
            case Key.RightShift: return "R-Shift";
            case Key.Digit1: return "1";
            case Key.Digit2: return "2";
            case Key.Digit3: return "3";
            case Key.Digit4: return "4";
            default: return k.ToString();
        }
    }

    void OpenLayoutEditor()
    {
        RefreshEditorOffsets();
        if (layoutEditor != null)
            layoutEditor.style.display = DisplayStyle.Flex;
    }

    void CloseLayoutEditor()
    {
        if (layoutEditor != null)
            layoutEditor.style.display = DisplayStyle.None;
        TouchLayoutChanged?.Invoke();
    }

    void RefreshEditorOffsets()
    {
        float s = GameSettings.StickScale;
        dragMove.SetOffset(GameSettings.MoveStickOffset, s);
        dragAtk.SetOffset(GameSettings.AttackStickOffset, s);
        dragSuper.SetOffset(GameSettings.SuperButtonOffset, s);
    }

    static void UpdatePercent(Label label, float value)
    {
        if (label != null)
            label.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}
