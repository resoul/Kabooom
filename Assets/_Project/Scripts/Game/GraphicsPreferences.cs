using UnityEngine;

internal static class GraphicsPreferences
{
    const string QualityKey = "Kabooom_GraphicsManualQuality";
    const string FrameLimitKey = "Kabooom_GraphicsFrameLimit";
    const string ShadowsKey = "Kabooom_GraphicsShadows";
    const string PowerSavingKey = "Kabooom_GraphicsPowerSaving";
    const int PowerSavingFrameLimit = 30;

    internal static string ManualQuality => PlayerPrefs.GetString(QualityKey, "");
    internal static int FrameLimit => NormalizeFrameLimit(PlayerPrefs.GetInt(FrameLimitKey, -1));
    internal static bool ShadowsEnabled => PlayerPrefs.GetInt(ShadowsKey, 1) != 0;
    internal static bool PowerSavingEnabled => PlayerPrefs.GetInt(PowerSavingKey, 0) != 0;
    internal static int EffectiveFrameLimit => PowerSavingEnabled ? PowerSavingFrameLimit : FrameLimit;

    internal static bool TryApplyManualQuality() =>
        GraphicsAutoQuality.TryApplyNamed(ManualQuality);

    internal static bool SetQuality(string name)
    {
        if (string.IsNullOrEmpty(name))
            PlayerPrefs.DeleteKey(QualityKey);
        else
        {
            if (!GraphicsAutoQuality.TryApplyNamed(name)) return false;
            PlayerPrefs.SetString(QualityKey, name);
        }
        PlayerPrefs.Save();
        return true;
    }

    internal static void SetFrameLimit(int limit)
    {
        PlayerPrefs.SetInt(FrameLimitKey, NormalizeFrameLimit(limit));
        PlayerPrefs.Save();
        ApplyOptions();
    }

    internal static void SetShadows(bool enabled)
    {
        PlayerPrefs.SetInt(ShadowsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplyOptions();
    }

    internal static void SetPowerSaving(bool enabled)
    {
        PlayerPrefs.SetInt(PowerSavingKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplyOptions();
    }

    internal static void ApplyOptions()
    {
        // On desktop VSync takes precedence over targetFrameRate.
        int limit = EffectiveFrameLimit;
        if (limit > 0) QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = limit;
        QualitySettings.shadows = ShadowsEnabled ? ShadowQuality.All : ShadowQuality.Disable;
    }

    internal static void Reset()
    {
        PlayerPrefs.DeleteKey(QualityKey);
        PlayerPrefs.DeleteKey(FrameLimitKey);
        PlayerPrefs.DeleteKey(ShadowsKey);
        PlayerPrefs.DeleteKey(PowerSavingKey);
        GraphicsAutoQuality.ClearSaved();
        PlayerPrefs.Save();
        ApplyOptions();
    }

    static int NormalizeFrameLimit(int limit) => limit is 30 or 60 or 120 ? limit : -1;
}
