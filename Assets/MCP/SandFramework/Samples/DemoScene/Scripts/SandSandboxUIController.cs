using UnityEngine;
using UnityEngine.UI;
using MCP.SandFramework.Runtime.Core;
using MCP.SandFramework.Runtime.Data;

namespace MCP.SandFramework.Samples
{
    public class SandSandboxUIController : MonoBehaviour
    {
        [Header("Tab System")]
        public Button btnTabSimulation;
        public GameObject panelSimulation;
        public Button btnTabBucket;
        public GameObject panelBucket;
        public Button btnTabPerformance;
        public GameObject panelPerformance;
        public Button btnTabColorStats;
        public GameObject panelColorStats;

        [Header("System References")]
        [SerializeField] private SandSimulationController simulationController;
        [SerializeField] private SandRuntimeStatsProvider statsProvider;

        [Header("Simulation Controls")]
        [SerializeField] private Slider sliderSimulationQuality;
        [SerializeField] private Slider sliderFlowSmoothness;
        [SerializeField] private Slider sliderPullArea;
        [SerializeField] private Slider sliderPullStrength;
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

            BindTabs();
            BindSimulationUI();
            UpdateSlidersFromSettings();

            // Default Tab
            SwitchTab(panelSimulation);
        }

        private void BindTabs()
        {
            if (btnTabSimulation != null) btnTabSimulation.onClick.AddListener(() => SwitchTab(panelSimulation));
            if (btnTabBucket != null) btnTabBucket.onClick.AddListener(() => SwitchTab(panelBucket));
            if (btnTabPerformance != null) btnTabPerformance.onClick.AddListener(() => SwitchTab(panelPerformance));
            if (btnTabColorStats != null) btnTabColorStats.onClick.AddListener(() => SwitchTab(panelColorStats));
        }

        private void SwitchTab(GameObject activePanel)
        {
            if (panelSimulation != null) panelSimulation.SetActive(panelSimulation == activePanel);
            if (panelBucket != null) panelBucket.SetActive(panelBucket == activePanel);
            if (panelPerformance != null) panelPerformance.SetActive(panelPerformance == activePanel);
            if (panelColorStats != null) panelColorStats.SetActive(panelColorStats == activePanel);
        }

        private void BindSimulationUI()
        {
            if (simulationController == null || simulationController.Settings == null) return;

            if (sliderSimulationQuality != null) sliderSimulationQuality.onValueChanged.AddListener(v => simulationController.Settings.simulationQuality = (int)v);
            if (sliderFlowSmoothness != null) sliderFlowSmoothness.onValueChanged.AddListener(v => simulationController.Settings.flowSmoothness = (int)v);
            if (sliderPullArea != null) sliderPullArea.onValueChanged.AddListener(v => simulationController.Settings.pullArea = v);
            if (sliderPullStrength != null) sliderPullStrength.onValueChanged.AddListener(v => simulationController.Settings.pullStrength = v);

            if (toggleDelayedErase != null) toggleDelayedErase.onValueChanged.AddListener(v => simulationController.Settings.useDelayedErasing = v);
            if (toggleNoise != null) toggleNoise.onValueChanged.AddListener(v => simulationController.Settings.enableNoiseColorOnVisual = v);
            if (toggleDebugZone != null) toggleDebugZone.onValueChanged.AddListener(v => simulationController.Settings.enableEraserZoneDebug = v);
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

            if (txtFPS != null) txtFPS.text = "FPS: " + statsProvider.FPS;
            if (txtMemory != null) txtMemory.text = "Memory: " + statsProvider.MemoryEstimateMB.ToString("F1") + " MB";
            if (txtParticles != null) txtParticles.text = "Particles: " + statsProvider.ActiveParticles + " (" + statsProvider.RemainingPercentage.ToString("F1") + "%)";
        }
    }
}
