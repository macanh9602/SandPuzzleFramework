using UnityEngine;
using MCP.SandFramework.Runtime.Data;

namespace MCP.SandFramework.Runtime.Core
{
    [RequireComponent(typeof(SandSimulationController))]
    [AddComponentMenu("MCP/Sand Framework/Sand Runtime Stats Provider")]
    public class SandRuntimeStatsProvider : MonoBehaviour
    {
        private SandSimulationController controller;
        private ColorStatsTracker colorTracker;

        public int FPS { get; private set; }
        public int ActiveParticles => colorTracker?.RemainingParticles ?? 0;
        public int TotalParticles { get; private set; }
        public int ActiveColors => colorTracker?.ColorStats.Count ?? 0;
        public float RemainingPercentage => TotalParticles == 0 ? 0 : (float)ActiveParticles / TotalParticles * 100f;
        public float MemoryEstimateMB { get; private set; }

        private float deltaTime = 0.0f;
        private float statsUpdateTimer = 0f;
        public float statsUpdateInterval = 0.25f;

        public void Initialize(SandGrid grid, int initialParticles)
        {
            controller = GetComponent<SandSimulationController>();
            TotalParticles = initialParticles;
            
            if (controller != null && controller.Settings != null)
            {
                colorTracker = new ColorStatsTracker(grid, controller.Settings.colorStatsTolerance);
            }

            if (controller != null && controller.SandData != null)
            {
                int w = controller.SandData.Width;
                int h = controller.SandData.Height;
                // Particle + Color Buffer approximations
                long bytes = (long)w * h * (16 + 4); 
                MemoryEstimateMB = bytes / (1024f * 1024f);
            }
        }

        private void Update()
        {
            deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
            FPS = Mathf.RoundToInt(1.0f / deltaTime);

            if (colorTracker == null) return;

            statsUpdateTimer += Time.unscaledDeltaTime;
            if (statsUpdateTimer >= statsUpdateInterval)
            {
                statsUpdateTimer = 0f;
                if (controller != null && controller.Settings != null && controller.Settings.enableLiveColorStats)
                {
                    colorTracker.UpdateStats();
                }
            }
        }

        private void OnDestroy()
        {
            if (colorTracker != null)
            {
                colorTracker.Dispose();
            }
        }
        
        public System.Collections.Generic.IReadOnlyList<ColorStat> GetColorStats()
        {
            return colorTracker?.ColorStats;
        }
    }
}
