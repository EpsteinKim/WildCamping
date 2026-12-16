using UnityEngine;

/// The faces of the long climb can be touched only while the player is near them; a face is far too fine to keep all of them in the physics.
public class Crags : MonoBehaviour
{
    public Transform player;
    public MeshCollider[] faces;

    const float Near = 45;

    void Update() => Wake(player.position);

    public void Wake(Vector3 at)
    {
        foreach (var f in faces)
        {
            // A switched off collider has no bounds, so ask the picture.
            bool near = f.GetComponent<Renderer>().bounds.SqrDistance(at) < Near * Near;
            if (f.enabled != near) f.enabled = near;
        }
    }
}
