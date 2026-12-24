using UnityEngine;

/// The shadow of the tent, cast by a copy that stands a little behind it as the light goes: what falls on the ground is the same, but the thin cloth never comes into its own shadow.
/// Under grazing light the renderer cannot tell the two sides of a creased cloth apart, and it broke out in black blotches.
public class ClothShade : MonoBehaviour
{
    const float Behind = 0.15f; // metres: under a light that grazes the cloth little of it counts, and the folds are a centimetre deep
    const float Under = 0.06f; // and below it: a sun as high as the cloth is steep (noon) runs along both, and no way behind parts them
    Day day;

    void LateUpdate() => Follow();

    public void Follow()
    {
        if (!day) day = FindAnyObjectByType<Day>(); // the camp is built before the day
        var light = day.sun.isActiveAndEnabled && day.sun.shadows != LightShadows.None ? day.sun : day.moon;
        transform.position = transform.parent.position + light.transform.forward * Behind + Vector3.down * Under;
    }
}
