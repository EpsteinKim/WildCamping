using UnityEngine;

/// Marks something in camp that the interact key works on.
public class CampSpot : MonoBehaviour
{
    public enum Kind { Fire, Wood, Seat, Lantern }
    public Kind kind;
    /// Seats only: where one sits, in this object's own space.
    public Vector3 top;
}
