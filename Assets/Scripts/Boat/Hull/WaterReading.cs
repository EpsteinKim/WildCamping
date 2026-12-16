using UnityEngine;

/// What can be believed of a height the engine reads from the water.
public static class WaterReading
{
    public const float Highest = 3; // metres; no wave of the lake or the pond comes near it

    /// The height read, or the still level when nothing was found or the number cannot be water: NaN and infinity fail the comparison too.
    public static float Sound(bool found, float read, float level) => found && Mathf.Abs(read - level) < Highest ? read : level;

    /// Whether the picture of the waves has come back from the GPU after the pipeline was made anew. Until then its buffer is memory nobody has written.
    public static bool Settled(int frames, float seconds) => frames > 20 && seconds > 0.5f;
}
