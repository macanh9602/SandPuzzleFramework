using UnityEngine;

[System.Serializable]
public struct Particle
{
    public byte Type;
    public Color32 Color;
    public byte NoiseColorRatio;
    public bool IsUpdated;

    public bool IsEmpty => Type == 0;
}

