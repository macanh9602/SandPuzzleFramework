using UnityEngine;
using UnityEngine.Serialization;

namespace MCP.SandFramework.Runtime
{
    [CreateAssetMenu(fileName = "SimulationSettings", menuName = "SandJob/Simulation Settings")]
    public class SimulationSettings : ScriptableObject
    {
        [Header("Simulation Settings")]
        [FormerlySerializedAs("simulationSubsteps")]
        [SerializeField, Range(1, 16)] public int simulationQuality = 16;
        
        [FormerlySerializedAs("diagonalSlideChancePercent")]
        [SerializeField, Range(0, 100)] public int flowSmoothness = 100;
        
        [SerializeField] public bool randomizeScanDirection = true;
        [SerializeField] public int randomSeed = 12345;
        [FormerlySerializedAs("suctionRadius")]
        [SerializeField, Min(0f)] public float pullArea = 12f;
        
        [FormerlySerializedAs("suctionStrength")]
        [SerializeField, Range(0f, 1f)] public float pullStrength = 0.85f;
        
        [SerializeField, Range(1, 64)] public int maxEraserGuides = 8;

        [Header("Input Settings")]
        [SerializeField] public bool useDelayedErasing = true;
        [SerializeField, Min(1)] public int particlesPerFrame = 200;
        [SerializeField, Range(1, 12)] public int eraseBrushRadius = 2;

        [Header("Color Management")]
        [SerializeField] public Color32 emptyCellColor = new Color32(0, 0, 0, 0);
        [SerializeField, Range(0, 255)] public byte eraseColorMatchThreshold = 30;

        [Header("Visual Noise")]
        [SerializeField] public bool enableNoiseColorOnVisual = true;
        [SerializeField, Range(0, 100)] public byte defaultNoiseColorRatio = 28;
        [SerializeField, Range(0, 100)] public byte noiseColorDarkenPercent = 18;
        [SerializeField, Range(0, 100)] public byte noiseColorLightenPercent = 16;

        [Header("Live Color Stats")]
        [SerializeField] public bool enableLiveColorStats = true;
        [SerializeField, Range(1, 64)] public byte colorStatsTolerance = 16;

        [Header("Debug")]
        [SerializeField] public bool enableDebugClearAllHotkey;
        [SerializeField] public KeyCode debugClearAllKey = KeyCode.C;
        [SerializeField] public bool enableEraserZoneDebug = true;
    }
}


