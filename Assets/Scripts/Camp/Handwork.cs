using System.Collections.Generic;
using UnityEngine;

/// A making that has its own things and motions of both hands (Melting, Twisting, Engraving; for Forage: ResinPicking). Making keeps the time, the stuff and the words; this only shows it.
public abstract class Handwork
{
    protected readonly Camper camper;
    protected readonly Transform eye;
    protected readonly Angler angler;
    protected readonly Transform root;
    static readonly Dictionary<Color, Material> skins = new();

    protected Handwork(Component making, Camper camper)
    {
        (this.camper, eye, angler) = (camper, making.GetComponentInChildren<Camera>().transform, making.GetComponent<Angler>());
        root = new GameObject("Handwork").transform;
    }

    /// Going to where it is done; true once the work itself can begin.
    public virtual bool Comes(float dt) => true;
    /// `t` seconds into the work of `length` seconds.
    public abstract void Show(float dt, float t, float length);
    /// `t` seconds after it was made. False once there is nothing more to see.
    public abstract bool After(float dt, float t);
    /// The things are put away; false once the body too is as it was.
    public virtual bool Leaves(float dt) => false;
    public virtual void Clear() { if (root) Pot.Discard(root.gameObject); }

    protected Vector3 View(float x, float y, float z) => eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(x, y, z);
    protected static float Ease(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

    protected Material Skin(Color colour, float smooth)
    {
        if (!skins.TryGetValue(colour, out var skin) || !skin) skins[colour] = skin = angler.Stained(colour, smooth);
        return skin;
    }

    protected Transform Part(string name, Mesh mesh, Material skin)
    {
        var part = Angler.Small(name, mesh, skin, root).transform;
        part.gameObject.AddComponent<Shed>().mesh = mesh;
        return part;
    }

    /// The mesh made for a part goes with it.
    protected class Shed : MonoBehaviour
    {
        public Mesh mesh;
        void OnDestroy() { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
    }
}
