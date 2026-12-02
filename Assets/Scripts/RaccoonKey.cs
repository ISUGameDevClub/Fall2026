using UnityEngine;

public static class RaccoonKey
{
    public static bool HasKey { get; private set; }

    public static void Grant()
    {
        HasKey = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        HasKey = false;
    }
}
