using UnityEngine;

namespace MCP.SandFramework.Runtime.Data
{
    [CreateAssetMenu(fileName = "RuntimePreset", menuName = "SandJob/Runtime Preset Profile")]
    public class SandRuntimePresetProfile : ScriptableObject
    {
        [Header("Preset Information")]
        public string presetName = "New Preset";
        [TextArea] public string description = "Description of this preset.";

        [Header("Simulation Overrides")]
        [Range(1, 16)] public int simulationQuality = 16;
        [Range(0, 100)] public int flowSmoothness = 100;
        [Min(0f)] public float pullArea = 12f;
        [Range(0f, 1f)] public float pullStrength = 0.85f;

        public void ApplyTo(SimulationSettings targetSettings)
        {
            if (targetSettings == null) return;

            targetSettings.simulationQuality = this.simulationQuality;
            targetSettings.flowSmoothness = this.flowSmoothness;
            targetSettings.pullArea = this.pullArea;
            targetSettings.pullStrength = this.pullStrength;

            #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(targetSettings);
            #endif
        }
    }
}
