using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// How a lure whittled by the fire looks (Tools/make_carved.py): its form, and the one picture of wood, paint, resin and tooth marks, which is laid together anew when one of them changes.
public partial class Angler
{
    public GameObject carvedModels;
    public Material carvedSkin;
    public Texture2D carvedPaint; // red: how pale the ash makes it, green: how dark the soot, blue: from which fish on it is scratched, alpha: resin over the pebble
    Transform carved, carvedSlim, carvedStout, slimVanes, stoutVanes;
    Material carvedLook;
    (int one, int fish, Carving.Cut cut) looksLike = (-1, -1, 0);
    static Color32[] wood, layers;

    /// One of its parts by name, in the hand, with this skin.
    public Transform CarvedPart(string name, Transform parent, Material skin)
    {
        var t = Instantiate(carvedModels.transform.Find(name).gameObject, parent, false).transform;
        t.GetComponent<MeshRenderer>().sharedMaterial = skin;
        return t;
    }

    /// Under the lure, beside spoon and minnow: the light forms for the rod and the water.
    void MakeCarved()
    {
        if (!carvedModels || !carvedSkin) return;
        carved = new GameObject("Carved lure").transform;
        carved.SetParent(lure, false);
        carvedLook = new Material(carvedSkin);
        (carvedSlim, carvedStout) = (CarvedPart("slim_far", carved, carvedLook), CarvedPart("stout_far", carved, carvedLook));
        (slimVanes, stoutVanes) = (Tail(false, carved, carvedLook), Tail(true, carved, carvedLook));
    }

    /// The feathers over the tail hook; the hair is a tuft like that of the bought lures (Hair).
    public Transform Tail(bool stout, Transform parent, Material skin)
    {
        var vanes = new GameObject("Feathers").transform; // about its root, so that it can grow
        vanes.SetParent(parent, false);
        CarvedPart("vanes", vanes, skin);
        vanes.localPosition = new Vector3(0, 0.0004f, stout ? -0.030f : -0.038f);
        return vanes;
    }

    /// The tuft of hair in its place, for the hand.
    public Transform HairTail(bool stout, Transform parent)
    {
        var tuft = Instantiate(hairs[0], parent, false);
        tuft.localScale = new Vector3(HairWide, HairLong / 2, HairWide);
        tuft.localPosition = new Vector3(0, 0, (stout ? -0.030f : -0.038f) - HairLong / 2);
        return tuft;
    }

    /// The one on the line with marks on it now.
    public void Mark(Carving.Cut cut)
    {
        if (Carved < 0) return;
        Carving.All[Carved] = cut;
        LookCarved();
    }

    /// The form and the picture of the carved lure that is on the line.
    void LookCarved()
    {
        if (!carved) return;
        carved.gameObject.SetActive(Carved >= 0);
        if (Carved < 0) return;
        var cut = Carving.All[Carved];
        carvedSlim.gameObject.SetActive(!Stout);
        carvedStout.gameObject.SetActive(Stout);
        slimVanes.gameObject.SetActive(!Stout && !cut.Has(Carving.Cut.Hair));
        stoutVanes.gameObject.SetActive(Stout && !cut.Has(Carving.Cut.Hair));
        var now = (Carved, Carving.Of(Carved, Catches).Count, cut);
        if (now == looksLike) return;
        looksLike = now;
        Paint(carvedLook, cut, now.Item2);
    }

    /// `done`: how much of it is painted, from the tail on.
    public void Paint(Material skin, Carving.Cut cut, int fish, float done = 1, bool resin = true)
    {
        var from = (Texture2D)carvedSkin.GetTexture("_BaseColorMap");
        wood ??= from.GetPixels32();
        layers ??= carvedPaint.GetPixels32();
        var old = skin.GetTexture("_BaseColorMap");
        var made = new Texture2D(from.width, from.height, TextureFormat.RGBA32, true) { name = "Carved lure", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        made.SetPixels32(Carving.Painted(wood, layers, from.width, cut, fish, done, resin));
        made.Apply(true);
        made.Compress(false);
        made.Apply(false, true);
        skin.SetTexture("_BaseColorMap", made);
        if (old != from) Pot.Discard(old);
    }
}
