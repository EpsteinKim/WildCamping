using UnityEngine;

/// Beds away from the camp: Sleeper knows one bag, so it is handed the nearest.
public class Bivouacs : MonoBehaviour
{
    public Sleeper sleeper;
    public Transform[] bags; // the one in camp too; all are the same model

    void Update()
    {
        if (sleeper.Busy) return;
        foreach (var bag in bags)
            if ((bag.position - sleeper.transform.position).sqrMagnitude < (sleeper.bag.position - sleeper.transform.position).sqrMagnitude) sleeper.bag = bag;
    }
}
