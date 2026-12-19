using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal sealed class AdaptiveBattleGraphics : MonoBehaviour
{
    const double WarmupSeconds = 2d;
    const double WindowSeconds = 1d;

    readonly FrameTiming[] timing = new FrameTiming[1];
    readonly BattleQualityBudget budget = new();
    MapManager map;
    MatchStats session;
    UniversalRenderPipelineAsset baseline;
    float baselineScale;
    double frameBudgetMs;
    int qualityIndex;
    int frameLimit;
    bool useFrameTiming;
    bool canSample;
    ulong lastTimedFrame;
    double sampleAfter;
    double windowEnd;

    void Awake() => map = FindAnyObjectByType<MapManager>();

    void LateUpdate()
    {
        MatchStats current = map != null && !MapManager.Loading ? map.Stats : null;
        int activeQuality = QualitySettings.GetQualityLevel();
        if (current == null || current.Result != null || !string.IsNullOrEmpty(GraphicsPreferences.ManualQuality))
        {
            if (session != null) ResetSession();
            return;
        }

        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (session != current || activeQuality != qualityIndex || pipeline != baseline)
        {
            ResetSession();
            if (pipeline == null) return;
            baseline = pipeline;
            baselineScale = baseline.renderScale;
            session = current;
            qualityIndex = activeQuality;
            frameLimit = Application.targetFrameRate;
            useFrameTiming = FrameTimingManager.IsFeatureEnabled();
        }

        if (Time.timeScale <= 0f || !Application.isFocused)
        {
            canSample = false;
            return;
        }

        double now = Time.realtimeSinceStartupAsDouble;
        if (!canSample || frameLimit != Application.targetFrameRate)
        {
            canSample = true;
            frameLimit = Application.targetFrameRate;
            RestartSampling(now);
        }
        if (now < sampleAfter) return;

        double gpuMs = 0d;
        if (useFrameTiming)
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].frameStartTimestamp != lastTimedFrame)
            {
                lastTimedFrame = timing[0].frameStartTimestamp;
                gpuMs = timing[0].gpuFrameTime;
            }
        }

        budget.AddFrame(Time.unscaledDeltaTime * 1000d, gpuMs, frameBudgetMs);
        if (now < windowEnd) return;

        windowEnd = now + WindowSeconds;
        frameBudgetMs = FrameBudgetMilliseconds(frameLimit);
        if (!budget.FinishWindow()) return;

        BattleVfx.DecorationDensity = budget.Level == 2 ? 0.4f : budget.Level == 1 ? 0.65f : 1f;
        ApplyRenderScale();
        RestartSampling(now);
    }

    void RestartSampling(double now)
    {
        budget.Interrupt();
        frameBudgetMs = FrameBudgetMilliseconds(frameLimit);
        sampleAfter = now + WarmupSeconds;
        windowEnd = sampleAfter + WindowSeconds;
        lastTimedFrame = 0;
    }

    void ApplyRenderScale()
    {
        // A runtime render-scale update keeps the existing renderer and its shadow and AA settings.
        baseline.renderScale = Mathf.Min(baselineScale,
            Mathf.Max(0.65f, baselineScale * (1f - 0.1f * budget.RenderLevel)));
    }

    void ResetSession()
    {
        if (baseline != null) baseline.renderScale = baselineScale;
        baseline = null;
        session = null;
        canSample = false;
        budget.Reset();
        BattleVfx.DecorationDensity = 1f;
    }

    void OnDisable()
    {
        if (session != null) ResetSession();
    }

    internal static double FrameBudgetMilliseconds(int limit)
    {
        double fps = limit > 0 ? limit : Application.isMobilePlatform ? 30d : 60d;
        double refresh = Screen.currentResolution.refreshRateRatio.value;
        if (refresh >= 20d && refresh <= 1000d)
        {
            if (Application.isMobilePlatform)
                fps = refresh / System.Math.Ceiling(refresh / fps - 0.005d);
            else if (limit <= 0 || Application.platform == RuntimePlatform.WebGLPlayer)
                fps = System.Math.Min(fps, refresh);
        }
        return 1000d / fps;
    }
}
