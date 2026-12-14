using UnityEngine;

public static class GameSession
{
    public static string SelectedHeroId { get; set; }
    public static string SelectedMapName { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        SelectedHeroId = null;
        SelectedMapName = null;
    }
}
