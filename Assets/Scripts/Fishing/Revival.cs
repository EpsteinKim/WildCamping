using UnityEngine;

/// What time out of the water costs a fish that is to be let go, and how long it then needs held in the water before it swims off. Numbers only; Angler holds it.
public static class Revival
{
    /// 0 fresh to 1 spent, from the seconds it was out of the water: held up, photographed, carried to the water. A big fish lasts longer.
    public static float Tired(float air, bool big) => Mathf.Clamp01((air - (big ? 20 : 12)) / 40);

    /// Extra seconds held in the water, facing the current or moved gently, before it kicks away. Running water gives it breath sooner.
    public static float Holding(float tired, bool current) => tired * 7 / (current ? 1.6f : 1);

    /// Too long out: even revived it wobbles off.
    public static bool Weak(float tired) => tired > 0.8f;
}
