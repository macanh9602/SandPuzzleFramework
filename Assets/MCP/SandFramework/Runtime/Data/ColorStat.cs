using UnityEngine;

[System.Serializable]
public struct ColorStat
{
    public Color32 color;
    public int count;
    public float percentage;

    public string HexCode => $"#{color.r:X2}{color.g:X2}{color.b:X2}";
}

