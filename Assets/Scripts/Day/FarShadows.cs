using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The two wide shadow maps of the sun or the moon take turns, one a frame; the two near ones, where trees sway before the eye, are drawn in every frame.
public class FarShadows : MonoBehaviour
{
    HDAdditionalLightData more;
    Light own;

    void OnEnable()
    {
        own = GetComponent<Light>();
        more = GetComponent<HDAdditionalLightData>();
    }

    void OnDisable() => more.SetShadowUpdateMode(ShadowUpdateMode.EveryFrame);

    void LateUpdate()
    {
        // In mist the mirror's cameras draw shadows too, and there is only one set to keep.
        bool turns = own.shadows != LightShadows.None && !Day.Misty && !Day.Skipping;
        more.SetShadowUpdateMode(turns ? ShadowUpdateMode.OnDemand : ShadowUpdateMode.EveryFrame);
        if (!turns) return;
        more.RequestSubShadowMapRendering(0);
        more.RequestSubShadowMapRendering(1);
        more.RequestSubShadowMapRendering(2 + Time.frameCount % 2);
    }
}
