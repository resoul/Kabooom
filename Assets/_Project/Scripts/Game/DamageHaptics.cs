using UnityEngine;

public static class DamageHaptics
{
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
    const float Interval = 1.5f;
    static float nextVibration;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => nextVibration = 0f;
#endif

    public static void OnLocalDamage()
    {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
        if (Time.unscaledTime < nextVibration || !GameSettings.DamageVibration) return;
        nextVibration = Time.unscaledTime + Interval;
        Handheld.Vibrate();
#endif
    }
}
