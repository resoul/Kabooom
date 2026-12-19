using UnityEngine;
using UnityEngine.InputSystem;

public static class GameSettings
{
    const string KeyMusicEnabled = "Kabooom_MusicEnabled";
    const string KeyMusicVolume = "Kabooom_MusicVolume";
    const string KeyMasterVolume = "Kabooom_MasterVolume";
    const string KeyAutoFlip = "Kabooom_AutoFlipCamera";
    const string KeyStickScale = "Kabooom_StickScale";
    const string KeyMouseAim = "Kabooom_MouseAim";
    const string KeyVibration = "Kabooom_DamageVibration";

    const string KeyBindUp = "Kabooom_KeyUp";
    const string KeyBindDown = "Kabooom_KeyDown";
    const string KeyBindLeft = "Kabooom_KeyLeft";
    const string KeyBindRight = "Kabooom_KeyRight";
    const string KeyBindFire = "Kabooom_KeyFire";
    const string KeyBindSuper = "Kabooom_KeySuper";

    const string KeyMoveX = "Kabooom_MoveX";
    const string KeyMoveY = "Kabooom_MoveY";
    const string KeyAtkX = "Kabooom_AtkX";
    const string KeyAtkY = "Kabooom_AtkY";
    const string KeySupX = "Kabooom_SupX";
    const string KeySupY = "Kabooom_SupY";

    public static bool MusicEnabled
    {
        get => PlayerPrefs.GetInt(KeyMusicEnabled, 1) == 1;
        set { PlayerPrefs.SetInt(KeyMusicEnabled, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static float MusicVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVolume, 0.55f));
        set { PlayerPrefs.SetFloat(KeyMusicVolume, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float MasterVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVolume, 1f));
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMasterVolume, v);
            PlayerPrefs.Save();
            AudioListener.volume = v;
        }
    }

    public static bool AutoFlipCamera
    {
        get => PlayerPrefs.GetInt(KeyAutoFlip, 0) == 1;
        set { PlayerPrefs.SetInt(KeyAutoFlip, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool DamageVibration
    {
        get => PlayerPrefs.GetInt(KeyVibration, 1) == 1;
        set { PlayerPrefs.SetInt(KeyVibration, value ? 1 : 0); PlayerPrefs.Save(); }
    }
    
    public static bool MouseAim
    {
        get => PlayerPrefs.GetInt(KeyMouseAim, 1) == 1;
        set { PlayerPrefs.SetInt(KeyMouseAim, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static float StickScale
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(KeyStickScale, 1f), 0.7f, 1.4f);
        set { PlayerPrefs.SetFloat(KeyStickScale, Mathf.Clamp(value, 0.7f, 1.4f)); PlayerPrefs.Save(); }
    }

    public static Key KeyUp
    {
        get => (Key)PlayerPrefs.GetInt(KeyBindUp, (int)Key.W);
        set { PlayerPrefs.SetInt(KeyBindUp, (int)value); PlayerPrefs.Save(); }
    }

    public static Key KeyDown
    {
        get => (Key)PlayerPrefs.GetInt(KeyBindDown, (int)Key.S);
        set { PlayerPrefs.SetInt(KeyBindDown, (int)value); PlayerPrefs.Save(); }
    }

    public static Key KeyLeft
    {
        get => (Key)PlayerPrefs.GetInt(KeyBindLeft, (int)Key.A);
        set { PlayerPrefs.SetInt(KeyBindLeft, (int)value); PlayerPrefs.Save(); }
    }

    public static Key KeyRight
    {
        get => (Key)PlayerPrefs.GetInt(KeyBindRight, (int)Key.D);
        set { PlayerPrefs.SetInt(KeyBindRight, (int)value); PlayerPrefs.Save(); }
    }

    public static Key KeyFire
    {
        get => (Key)PlayerPrefs.GetInt(KeyBindFire, (int)Key.Space);
        set { PlayerPrefs.SetInt(KeyBindFire, (int)value); PlayerPrefs.Save(); }
    }

    public static Key KeySuper
    {
        get => (Key)PlayerPrefs.GetInt(KeyBindSuper, (int)Key.Q);
        set { PlayerPrefs.SetInt(KeyBindSuper, (int)value); PlayerPrefs.Save(); }
    }

    public static Vector2 MoveStickOffset
    {
        get => new Vector2(PlayerPrefs.GetFloat(KeyMoveX, 0f), PlayerPrefs.GetFloat(KeyMoveY, 0f));
        set { PlayerPrefs.SetFloat(KeyMoveX, value.x); PlayerPrefs.SetFloat(KeyMoveY, value.y); PlayerPrefs.Save(); }
    }

    public static Vector2 AttackStickOffset
    {
        get => new Vector2(PlayerPrefs.GetFloat(KeyAtkX, 0f), PlayerPrefs.GetFloat(KeyAtkY, 0f));
        set { PlayerPrefs.SetFloat(KeyAtkX, value.x); PlayerPrefs.SetFloat(KeyAtkY, value.y); PlayerPrefs.Save(); }
    }

    public static Vector2 SuperButtonOffset
    {
        get => new Vector2(PlayerPrefs.GetFloat(KeySupX, 0f), PlayerPrefs.GetFloat(KeySupY, 0f));
        set { PlayerPrefs.SetFloat(KeySupX, value.x); PlayerPrefs.SetFloat(KeySupY, value.y); PlayerPrefs.Save(); }
    }

    public static void ResetTouchLayout()
    {
        MoveStickOffset = Vector2.zero;
        AttackStickOffset = Vector2.zero;
        SuperButtonOffset = Vector2.zero;
        StickScale = 1f;
    }

    public static void ApplyAll()
    {
        AudioListener.volume = MasterVolume;
    }
}
