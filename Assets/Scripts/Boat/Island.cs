using UnityEngine;

/// The island in the lake. Coming to its old fire ring is a rest like at the other camps: the journey is saved and one wakes here.
public class Island : MonoBehaviour
{
    public static readonly Vector2 Centre = new(640, -110);
    public const float Reach = 60;

    public Transform player, ring;
    CharacterController body;
    bool rested;

    void Start() => body = player.GetComponent<CharacterController>();

    public static bool On(Vector3 p) => (new Vector2(p.x, p.z) - Centre).sqrMagnitude < Reach * Reach;

    void Update()
    {
        float away = (player.position - ring.position).magnitude;
        if (away > 30) rested = false;
        if (rested || away > 5.5f || !body.enabled || !body.isGrounded) return; // one wakes where one stands
        rested = true;
        Frame.RestHere();
    }
}
