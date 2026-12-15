using UnityEngine;

/// Turns the terrain's tree list into objects, because the GPU can batch and occlusion-cull those but not terrain trees.
/// The terrain keeps the list for placement and trunk collision.
public class Trees : MonoBehaviour
{
    public Terrain ground;
    public GameObject[] looks;

    void Awake() => Spawn();

    public void Spawn()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var data = ground.terrainData;
        var origin = ground.transform.position;
        var trees = data.treeInstances;
        foreach (var t in trees)
        {
            var tree = Instantiate(looks[t.prototypeIndex], origin + Vector3.Scale(t.position, data.size),
                Quaternion.Euler(0, t.rotation * Mathf.Rad2Deg, 0), transform);
            tree.transform.localScale = new Vector3(t.widthScale, t.heightScale, t.widthScale);
        }
        Debug.Log($"{trees.Length} trees in {watch.ElapsedMilliseconds} ms");
    }
}
