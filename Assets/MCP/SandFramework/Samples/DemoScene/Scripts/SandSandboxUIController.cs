using UnityEngine;
using UnityEngine.UI;
using MCP.SandFramework.Runtime.Core;
using MCP.SandFramework.Runtime.Data;

namespace MCP.SandFramework.Samples
{
    public class SandSandboxUIController : MonoBehaviour
    {
        [Header("System References")]
        [SerializeField] private SandSimulationController simulationController;
        [SerializeField] private SandRuntimeStatsProvider statsProvider;

        [Header("Runtime Controls")]
        [SerializeField] private Button btnPlay;
        [SerializeField] private Button btnPause;
        [SerializeField] private Button btnReload;
        [SerializeField] private Button btnClearAll;

        [Header("Simulation Controls")]
        [SerializeField] private Slider sliderSimulationQuality;
        [SerializeField] private Slider sliderFlowSmoothness;
        [SerializeField] private Slider sliderPullArea;
        [SerializeField] private Slider sliderPullStrength;

        [Header("Eraser & Visuals")]
        [SerializeField] private Toggle toggleDelayedErase;
        [SerializeField] private Toggle toggleNoise;
        [SerializeField] private Toggle toggleDebugZone;

        [Header("Stats UI")]
        [SerializeField] private Text txtFPS;
        [SerializeField] private Text txtMemory;
        [SerializeField] private Text txtParticles;

        private void Start()
        {
            if (simulationController == null) simulationController = Object.FindFirstObjectByType<SandSimulationController>();
            if (statsProvider == null && simulationController != null) statsProvider = simulationController.GetComponent<SandRuntimeStatsProvider>();

            BindUI();
            UpdateSlidersFromSettings();
        }

        private void BindUI()
        {
            if (simulationController == null || simulationController.Settings == null) return;

            // Buttons
            if (btnPlay != null) btnPlay.onClick.AddListener(() => Time.timeScale = 1f);
            if (btnPause != null) btnPause.onClick.AddListener(() => Time.timeScale = 0f);
            
            if (btnReload != null) btnReload.onClick.AddListener(() => {
                if (simulationController != null)
                {
                    simulationController.Initialize();
                }
            });
            
            if (btnClearAll != null) btnClearAll.onClick.AddListener(() => {
                if (simulationController != null)
                {
                    // Erase everything
                    simulationController.ClearEraserQueueAndGuides();
                    // A proper clear would require modifying grid directly, but this is a quick sample implementation
                    // You can erase by color matching everything, or add a Clear API to the grid.
                    // For now, reload is the main feature.
                    simulationController.Initialize(); 
                }
            });

            // Sliders
            if (sliderSimulationQuality != null)
            {
                sliderSimulationQuality.onValueChanged.AddListener(v => simulationController.Settings.simulationQuality = (int)v);
            }
            if (sliderFlowSmoothness != null)
            {
                sliderFlowSmoothness.onValueChanged.AddListener(v => simulationController.Settings.flowSmoothness = (int)v);
            }
            if (sliderPullArea != null)
            {
                sliderPullArea.onValueChanged.AddListener(v => simulationController.Settings.pullArea = v);
            }
            if (sliderPullStrength != null)
            {
                sliderPullStrength.onValueChanged.AddListener(v => simulationController.Settings.pullStrength = v);
            }

            // Toggles
            if (toggleDelayedErase != null)
            {
                toggleDelayedErase.onValueChanged.AddListener(v => simulationController.Settings.useDelayedErasing = v);
            }
            if (toggleNoise != null)
            {
                toggleNoise.onValueChanged.AddListener(v => simulationController.Settings.enableNoiseColorOnVisual = v);
            }
            if (toggleDebugZone != null)
            {
                toggleDebugZone.onValueChanged.AddListener(v => simulationController.Settings.enableEraserZoneDebug = v);
            }
        }

        private void UpdateSlidersFromSettings()
        {
            if (simulationController == null || simulationController.Settings == null) return;
            var s = simulationController.Settings;

            if (sliderSimulationQuality != null) sliderSimulationQuality.value = s.simulationQuality;
            if (sliderFlowSmoothness != null) sliderFlowSmoothness.value = s.flowSmoothness;
            if (sliderPullArea != null) sliderPullArea.value = s.pullArea;
            if (sliderPullStrength != null) sliderPullStrength.value = s.pullStrength;

            if (toggleDelayedErase != null) toggleDelayedErase.isOn = s.useDelayedErasing;
            if (toggleNoise != null) toggleNoise.isOn = s.enableNoiseColorOnVisual;
            if (toggleDebugZone != null) toggleDebugZone.isOn = s.enableEraserZoneDebug;
        }

        private void Update()
        {
            if (statsProvider == null) return;

            if (txtFPS != null) txtFPS.text = $"FPS: {statsProvider.FPS}";
            if (txtMemory != null) txtMemory.text = $"Memory: {statsProvider.MemoryEstimateMB:F1} MB";
            if (txtParticles != null) txtParticles.text = $"Particles: {statsProvider.ActiveParticles} ({statsProvider.RemainingPercentage:F1}%)";
        }

        public void ApplyPreset(SandRuntimePresetProfile profile)
        {
            if (simulationController == null || profile == null) return;
            profile.ApplyTo(simulationController.Settings);
            UpdateSlidersFromSettings();
        }
    }
}
