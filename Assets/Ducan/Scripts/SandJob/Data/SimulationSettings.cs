using UnityEngine;

namespace SandJob.Data
{
    [CreateAssetMenu(fileName = "SimulationSettings", menuName = "SandJob/Simulation Settings")]
    public class SimulationSettings : ScriptableObject
    {
        [Header("Simulation Settings")]
        [SerializeField, Range(1, 8)] public int simulationSubsteps = 2;
        [SerializeField, Range(0, 100)] public int diagonalSlideChancePercent = 100;
        [SerializeField] public bool randomizeScanDirection = true;
        [SerializeField] public int randomSeed = 12345;
        [SerializeField, Min(0f)] public float suctionRadius = 12f;
        [SerializeField, Range(0f, 1f)] public float suctionStrength = 0.85f;
        [SerializeField, Range(1, 64)] public int maxEraserGuides = 8;

        [Header("Input Settings")]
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