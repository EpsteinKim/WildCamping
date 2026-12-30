using UnityEngine;

/// Marks something in camp that the interact key works on.
public class CampSpot : MonoBehaviour
{
    public enum Kind { Fire, Wood, Seat, Lantern, Pot, Bed, Block, Flask, Cup, Boat, Bath, Hung, Rod, Lure, Rest, Dry, Trade, Bench, Smoke }
    public Kind kind;
    /// Seats only: where one sits, in this object's own space.
    public Vector3 top;
    /// Seats only: what one turns to when sitting down; the camp's fire when empty.
    public Transform facing;
}
