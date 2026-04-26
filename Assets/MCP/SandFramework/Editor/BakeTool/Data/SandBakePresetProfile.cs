using MCP.SandFramework.Runtime.Utilities;
using UnityEngine;

namespace MCP.SandFramework.Editor
{
    [CreateAssetMenu(fileName = "SandBakePresetProfile", menuName = "SandJob/Bake Preset Profile")]
    public class SandBakePresetProfile : ScriptableObject
    {
        [Header("Bake Settings")]
        [Min(1)] public int upscaleMultiplier = 1;
        [Range(1, 64)] public byte colorStatsTolerance = 16;
        [Range(0, 100)] public byte particleNoiseColorRatio = 28;

        [Header("Image Filter Settings")]
        public ImageCoordinateColorSettings converterSettings = new ImageCoordinateColorSettings();
    }
}


