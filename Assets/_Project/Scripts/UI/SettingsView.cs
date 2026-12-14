using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class SettingsView
{
    enum BindSlot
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
        readonly VisualElement element;
        readonly Func<Vector2> getter;
        readonly Action<Vector2> setter;

        int activePointer = -1;
        Vector2 startPointer;
        Vector2 startOffset;

        public DraggableControl(VisualElement element, Func<Vector2> getter, Action<Vector2> setter)
        {
            this.element = element;
            this.getter = getter;
            this.setter = setter;

            element.RegisterCallback<PointerDownEvent>(OnDown);
            element.RegisterCallback<PointerMoveEvent>(OnMove);
            element.RegisterCallback<PointerUpEvent>(OnUp);
            element.RegisterCallback<PointerCancelEvent>(OnCancel);
        }

        public void Refresh(float scale)
        {
            Vector2 offset = getter();
            element.style.translate = new Translate(offset.x, offset.y);
            element.style.scale = new Scale(new Vector3(scale, scale, 1f));
        }

        void OnDown(PointerDownEvent evt)
        {
            if (activePointer != -1) return;
            activePointer = evt.pointerId;
            startPointer = evt.position;
            startOffset = getter();
            element.CapturePointer(activePointer);
            evt.StopPropagation();
        }

        void OnMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Vector2 delta = (Vector2)evt.position - startPointer;
            Vector2 next = startOffset + delta;
            setter(next);
            element.style.translate = new Translate(next.x, next.y);
            evt.StopPropagation();
        }

        void OnUp(PointerUpEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Release();
            evt.StopPropagation();
        }

        void OnCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Release();
        }

        void Release()
        {
            if (activePointer != -1 && element.HasPointerCapture(activePointer))
                element.ReleasePointer(activePointer);
            activePointer = -1;
        }
    }

    readonly VisualElement root;
    readonly VisualElement mainView;
    readonly VisualElement layoutEditor;

    readonly Toggle musicToggle;
    readonly Slider musicSlider;
    readonly Label musicVolLabel;
    readonly Slider masterSlider;
    readonly Label masterVolLabel;
    readonly Toggle flipToggle;
    readonly Slider scaleSlider;
    readonly Label scaleVolLabel;

    readonly Button bindUpBtn;
    readonly Button bindDownBtn;
    readonly Button bindLeftBtn;
    readonly Button bindRightBtn;
    readonly Button bindFireBtn;
    readonly Button bindSuperBtn;

    readonly DraggableControl dragMove;
    readonly DraggableControl dragAtk;
    readonly DraggableControl dragSuper;

    BindSlot waitingSlot;

    public bool IsWaitingForKey => waitingSlot != BindSlot.None;

    public event Action CloseClicked;
    public event Action<bool> MusicEnabledChanged;
    public event Action<float> MusicVolumeChanged;
    public event Action<float> MasterVolumeChanged;
    public event Action<bool> AutoFlipChanged;
    public event Action TouchLayoutChanged;

    public SettingsView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        mainView = container.Q<VisualElement>("main-view");
        layoutEditor = container.Q<VisualElement>("layout-editor");

        musicToggle = container.Q<Toggle>("music-toggle");
        musicSlider = container.Q<Slider>("music-slider");
        musicVolLabel = container.Q<Label>("music-vol-label");
        masterSlider = container.Q<Slider>("master-slider");
        masterVolLabel = container.Q<Label>("master-vol-label");
        flipToggle = container.Q<Toggle>("flip-toggle");
        scaleSlider = container.Q<Slider>("scale-slider");
        scaleVolLabel = container.Q<Label>("scale-vol-label");

        bindUpBtn = container.Q<Button>("bind-up");
        bindDownBtn = container.Q<Button>("bind-down");
        bindLeftBtn = container.Q<Button>("bind-left");
        bindRightBtn = container.Q<Button>("bind-right");
        bindFireBtn = container.Q<Button>("bind-fire");
        bindSuperBtn = container.Q<Button>("bind-super");

        container.Q<Button>("close-btn").clicked += () =>
        {
            CancelKeyWait();
            CloseClicked?.Invoke();
        };

        musicToggle.RegisterValueChangedCallback(evt => MusicEnabledChanged?.Invoke(evt.newValue));
        musicSlider.RegisterValueChangedCallback(evt =>
        {
            musicVolLabel.text = Mathf.RoundToInt(evt.newValue) + "%";
            MusicVolumeChanged?.Invoke(evt.newValue / 100f);
        });
        masterSlider.RegisterValueChangedCallback(evt =>
        {
            masterVolLabel.text = Mathf.RoundToInt(evt.newValue) + "%";
            MasterVolumeChanged?.Invoke(evt.newValue / 100f);
        });
        flipToggle.RegisterValueChangedCallback(evt => AutoFlipChanged?.Invoke(evt.newValue));
        scaleSlider.RegisterValueChangedCallback(evt =>
        {
            scaleVolLabel.text = Mathf.RoundToInt(evt.newValue) + "%";
            GameSettings.StickScale = evt.newValue / 100f;
            TouchLayoutChanged?.Invoke();
        });

        bindUpBtn.clicked += () => StartKeyWait(BindSlot.Up);
        bindDownBtn.clicked += () => StartKeyWait(BindSlot.Down);
        bindLeftBtn.clicked += () => StartKeyWait(BindSlot.Left);
        bindRightBtn.clicked += () => StartKeyWait(BindSlot.Right);
        bindFireBtn.clicked += () => StartKeyWait(BindSlot.Fire);
        bindSuperBtn.clicked += () => StartKeyWait(BindSlot.Super);

        dragMove = new DraggableControl(container.Q<VisualElement>("edit-move"),
            () => GameSettings.MoveStickOffset, v => GameSettings.MoveStickOffset = v);
        dragAtk = new DraggableControl(container.Q<VisualElement>("edit-atk"),
            () => GameSettings.AttackStickOffset, v => GameSettings.AttackStickOffset = v);
        dragSuper = new DraggableControl(container.Q<VisualElement>("edit-super"),
            () => GameSettings.SuperButtonOffset, v => GameSettings.SuperButtonOffset = v);

        container.Q<Button>("edit-layout-btn").clicked += OpenLayoutEditor;
        container.Q<Button>("layout-reset-btn").clicked += () =>
        {
            GameSettings.ResetTouchLayout();
            scaleSlider.SetValueWithoutNotify(100f);
            scaleVolLabel.text = "100%";
            RefreshDraggablePositions();
            TouchLayoutChanged?.Invoke();
        };
        container.Q<Button>("layout-done-btn").clicked += () =>
        {
            CloseLayoutEditor();
            TouchLayoutChanged?.Invoke();
        };

        CloseLayoutEditor();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        if (!visible)
        {
            CancelKeyWait();
            CloseLayoutEditor();
        }
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void Open()
    {
        musicToggle.SetValueWithoutNotify(GameSettings.MusicEnabled);
        float mPct = Mathf.Round(GameSettings.MusicVolume * 100f);
        musicSlider.SetValueWithoutNotify(mPct);
        musicVolLabel.text = Mathf.RoundToInt(mPct) + "%";

        float aPct = Mathf.Round(GameSettings.MasterVolume * 100f);
        masterSlider.SetValueWithoutNotify(aPct);
        masterVolLabel.text = Mathf.RoundToInt(aPct) + "%";

        flipToggle.SetValueWithoutNotify(GameSettings.AutoFlipCamera);

        float sPct = Mathf.Round(GameSettings.StickScale * 100f);
        scaleSlider.SetValueWithoutNotify(sPct);
        scaleVolLabel.text = Mathf.RoundToInt(sPct) + "%";

        RefreshKeyLabels();
        CloseLayoutEditor();
        SetVisible(true);
    }

    public bool TryPollKeyRebind()
    {
        if (waitingSlot == BindSlot.None) return false;
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            CancelKeyWait();
            return true;
        }

        foreach (var keyControl in kb.allKeys)
        {
            if (keyControl == null || !keyControl.wasPressedThisFrame) continue;
            Key key = keyControl.keyCode;
            if (key == Key.None || key == Key.Escape) continue;

            AssignKey(waitingSlot, key);
            CancelKeyWait();
            return true;
        }
        return false;
    }

    void StartKeyWait(BindSlot slot)
    {
        waitingSlot = slot;
        RefreshKeyLabels();
    }

    void CancelKeyWait()
    {
        waitingSlot = BindSlot.None;
        RefreshKeyLabels();
    }

    static void AssignKey(BindSlot slot, Key key)
    {
        switch (slot)
        {
            case BindSlot.Up: GameSettings.KeyUp = key; break;
            case BindSlot.Down: GameSettings.KeyDown = key; break;
            case BindSlot.Left: GameSettings.KeyLeft = key; break;
            case BindSlot.Right: GameSettings.KeyRight = key; break;
            case BindSlot.Fire: GameSettings.KeyFire = key; break;
            case BindSlot.Super: GameSettings.KeySuper = key; break;
        }
    }

    void RefreshKeyLabels()
    {
        SetBindButton(bindUpBtn, BindSlot.Up, GameSettings.KeyUp);
        SetBindButton(bindDownBtn, BindSlot.Down, GameSettings.KeyDown);
        SetBindButton(bindLeftBtn, BindSlot.Left, GameSettings.KeyLeft);
        SetBindButton(bindRightBtn, BindSlot.Right, GameSettings.KeyRight);
        SetBindButton(bindFireBtn, BindSlot.Fire, GameSettings.KeyFire);
        SetBindButton(bindSuperBtn, BindSlot.Super, GameSettings.KeySuper);
    }

    void SetBindButton(Button btn, BindSlot slot, Key key)
    {
        bool waiting = waitingSlot == slot;
        btn.text = waiting ? "PRESS KEY..." : key.ToString();
        if (waiting) btn.AddToClassList("bind-btn--waiting");
        else btn.RemoveFromClassList("bind-btn--waiting");
    }

    void OpenLayoutEditor()
    {
        CancelKeyWait();
        mainView.style.display = DisplayStyle.None;
        layoutEditor.style.display = DisplayStyle.Flex;
        RefreshDraggablePositions();
    }

    void CloseLayoutEditor()
    {
        layoutEditor.style.display = DisplayStyle.None;
        mainView.style.display = DisplayStyle.Flex;
    }

    void RefreshDraggablePositions()
    {
        float s = GameSettings.StickScale;
        dragMove.Refresh(s);
        dragAtk.Refresh(s);
        dragSuper.Refresh(s);
    }
}
