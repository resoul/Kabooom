using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal static class GraphicsAutoQuality
{
    const string PreferenceKey = "Kabooom_AutoGraphicsQuality_v1";
    const double WarmupSeconds = 0.30;
    const double SampleSeconds = 0.45;
    const int MinimumSamples = 8;

    internal enum Tier { Low, Medium, High, Ultra }
    internal enum Platform { Desktop, Mobile, Web }

    internal static Tier HardwareCeiling(Platform platform, bool gpuKnown, int shaderLevel,
        int memoryMiB, int gpuMemoryMiB, int cores)
    {
        if (!gpuKnown || shaderLevel < 30) return Tier.Low;

        if (platform == Platform.Web)
            return shaderLevel >= 35 && (memoryMiB == 0 || memoryMiB >= 4096) ? Tier.Medium : Tier.Low;

        if (memoryMiB < 4096 || cores < 4) return Tier.Low;

        if (platform == Platform.Mobile)
            return memoryMiB >= 6144 && cores >= 6 && shaderLevel >= 45 ? Tier.High : Tier.Medium;

        if (shaderLevel < 45 || memoryMiB < 8192 || cores < 6) return Tier.Medium;
        return memoryMiB >= 16384 && gpuMemoryMiB >= 8192 && cores >= 8 ? Tier.Ultra : Tier.High;
    }

    internal static Tier DetectHardware()
    {
        Platform platform = Application.platform == RuntimePlatform.WebGLPlayer ? Platform.Web
            : Application.isMobilePlatform ? Platform.Mobile : Platform.Desktop;
        string gpu = SystemInfo.graphicsDeviceName?.Trim();
        bool gpuKnown = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null
            && !string.IsNullOrEmpty(gpu)
            && !gpu.Equals("Unknown", StringComparison.OrdinalIgnoreCase)
            && gpu.IndexOf("SwiftShader", StringComparison.OrdinalIgnoreCase) < 0
            && gpu.IndexOf("llvmpipe", StringComparison.OrdinalIgnoreCase) < 0
            && gpu.IndexOf("Basic Render Driver", StringComparison.OrdinalIgnoreCase) < 0;
        return HardwareCeiling(platform, gpuKnown, SystemInfo.graphicsShaderLevel, SystemInfo.systemMemorySize,
            SystemInfo.graphicsMemorySize, SystemInfo.processorCount);
    }

    internal static bool TryRestore()
    {
        string saved = PlayerPrefs.GetString(PreferenceKey, "");
        if (!TryApplyNamed(saved)) return false;
        Debug.Log($"Graphics auto: restored {saved}");
        return true;
    }

    internal static bool TryApplyNamed(string name) =>
        Enum.TryParse(name, out Tier tier) && name == tier.ToString() && Apply(tier);

    internal static void ClearSaved() => PlayerPrefs.DeleteKey(PreferenceKey);

    internal static bool Apply(Tier tier)
    {
        int qualityLevel = Array.IndexOf(QualitySettings.names, tier.ToString());
        if (qualityLevel < 0) return false;
        if (qualityLevel != QualitySettings.GetQualityLevel())
            QualitySettings.SetQualityLevel(qualityLevel, true);
        return true;
    }

    internal static void Save(Tier tier)
    {
        if (!Apply(tier)) return;
        PlayerPrefs.SetString(PreferenceKey, tier.ToString());
        PlayerPrefs.Save();
    }

    internal static bool FitsBudget(Tier tier, double p90Milliseconds)
    {
        double budget = tier >= Tier.High ? 20d : tier == Tier.Medium ? 24d : 36d;
        return p90Milliseconds <= budget;
    }

    internal static int ProbeFrameRate()
    {
        if (!Application.isMobilePlatform) return 60;
        double refresh = Screen.currentResolution.refreshRateRatio.value;
        if (double.IsNaN(refresh) || double.IsInfinity(refresh) || refresh < 60) return 60;
        // Mobile players round the request down to a divisor of screen refresh.
        return (int)Math.Ceiling(refresh / Math.Ceiling(refresh / 120d));
    }

    internal static IEnumerator Measure(Tier ceiling, Action<Tier, bool> completed)
    {
        double focusDeadline = Time.realtimeSinceStartupAsDouble + 1d;
        while (!Application.isFocused && Time.realtimeSinceStartupAsDouble < focusDeadline)
            yield return null;
        if (!Application.isFocused)
        {
            completed(Tier.Low, false);
            yield break;
        }

        var samples = new List<double>(128);
        for (Tier tier = ceiling; tier > Tier.Low; tier--)
        {
            if (!Apply(tier)) continue;
            double warmupEnd = Time.realtimeSinceStartupAsDouble + WarmupSeconds;
            do
            {
                yield return null;
                if (!Application.isFocused)
                {
                    completed(Tier.Low, false);
                    yield break;
                }
            } while (Time.realtimeSinceStartupAsDouble < warmupEnd);

            samples.Clear();
            double previous = Time.realtimeSinceStartupAsDouble;
            double sampleEnd = previous + SampleSeconds;
            do
            {
                yield return null;
                if (!Application.isFocused)
                {
                    completed(Tier.Low, false);
                    yield break;
                }
                double now = Time.realtimeSinceStartupAsDouble;
                samples.Add((now - previous) * 1000d);
                previous = now;
            } while (previous < sampleEnd);

            if (samples.Count < MinimumSamples) continue;
            samples.Sort();
            double p90 = samples[(int)Math.Ceiling(samples.Count * 0.90) - 1];
            if (!FitsBudget(tier, p90)) continue;
            completed(tier, true);
            yield break;
        }
        completed(Tier.Low, true);
    }
}
