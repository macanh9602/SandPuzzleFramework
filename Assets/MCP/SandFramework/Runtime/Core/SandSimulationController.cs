using UnityEngine;
using MCP.SandFramework.Runtime.Data;
using MCP.SandFramework.Runtime;
using System.Collections.Generic;

namespace MCP.SandFramework.Runtime.Core
{
    [AddComponentMenu("MCP/Sand Framework/Sand Simulation Controller")]
    public class SandSimulationController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private MeshRenderer displayRenderer;
        public MeshRenderer DisplayRenderer => displayRenderer;

        [SerializeField] private SimulationSettings settings;
        public SimulationSettings Settings => settings;

        [SerializeField] private SandDataAsset sandData;
        public SandDataAsset SandData => sandData;

        // Internal systems
        private SandGrid grid;
        private InteractionManager interactionManager;
        private SandRenderer sandRenderer;
        private SimulationProcessor processor;
        private SandEraserSystem eraserSystem;

        private bool isInitialized = false;
        private uint frameCount = 0;

        private void Start()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (isInitialized) Dispose();

            if (sandData == null || settings == null || displayRenderer == null)
            {
                Debug.LogWarning("[SandSimulationController] Missing required references for initialization. Please check your setup.");
                return;
            }

            grid = new SandGrid(sandData.Width, sandData.Height, sandData.BakedUpscaleMultiplier);
            var particleArray = grid.ParticleGrid;
            var sourceParticles = sandData.Particles;
            if (sourceParticles != null)
            {
                int length = Mathf.Min(particleArray.Length, sourceParticles.Length);
                Unity.Collections.NativeArray<Particle>.Copy(sourceParticles, 0, particleArray, 0, length);
            }

            interactionManager = new InteractionManager(grid, displayRenderer, settings.eraseBrushRadius, settings.eraseColorMatchThreshold, sandData.BakedUpscaleMultiplier);

            eraserSystem = new SandEraserSystem(grid, interactionManager);

            sandRenderer = new SandRenderer(displayRenderer, grid, grid.Width, grid.Height, settings.enableNoiseColorOnVisual, settings.defaultNoiseColorRatio, settings.noiseColorDarkenPercent, settings.noiseColorLightenPercent);

            processor = new SimulationProcessor(grid, settings.flowSmoothness, settings.randomizeScanDirection, settings.randomSeed, settings.pullArea, settings.pullStrength);

            var statsProvider = GetComponent<SandRuntimeStatsProvider>();
            if (statsProvider != null)
            {
                int initialCount = sandData.TotalParticles;
                statsProvider.Initialize(grid, initialCount);
            }

            isInitialized = true;
            frameCount = 0;
        }

        private void Update()
        {
            if (!isInitialized) return;

            frameCount++;

            // Update runtime settings for UI integration
            processor.UpdateSettings(settings.flowSmoothness, settings.randomizeScanDirection, settings.randomSeed, settings.pullArea, settings.pullStrength);

            // Process delayed erasing
            eraserSystem.ProcessDelayedErasing(settings.useDelayedErasing, settings.particlesPerFrame, settings.emptyCellColor, out int _);

            // Run Physics Jobs
            int substeps = settings.simulationQuality;
            Unity.Collections.NativeArray<Vector2> eraserGuidesNative = eraserSystem.BuildEraserGuidesNative();

            bool gridChanged = processor.Simulate(substeps, frameCount, eraserGuidesNative, settings.enableEraserZoneDebug, out Unity.Collections.NativeReference<int> gridChangedRef);

            gridChangedRef.Dispose();
            if (eraserGuidesNative.IsCreated) eraserGuidesNative.Dispose();

            // Render Output
            sandRenderer.RenderGrid(default);
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (!isInitialized) return;

            eraserSystem?.ClearQueue();
            eraserSystem?.ClearGuides();

            sandRenderer?.Dispose();
            grid?.Dispose();

            isInitialized = false;
        }

        // =========================================================================================
        // FACADE LAYER (Backward Compatibility)
        // =========================================================================================

        public bool TryEraseFromWorldRay(Ray ray, float maxDistance = 100f, bool justCheckLowestRow = true)
        {
            if (eraserSystem == null) return false;
            return eraserSystem.TryEraseFromWorldRay(ray, maxDistance, justCheckLowestRow);
        }

        public int TryEraseByColorFromWorldRay(Ray ray, float maxDistance, Color32 targetColor, out Vector2 relativePosition, out Vector3 worldPosition, bool justCheckLowestRow = true, int maxParticlesToErasePerClick = 0)
        {
            relativePosition = Vector2.zero;
            worldPosition = Vector3.zero;
            if (eraserSystem == null || settings == null) return 0;

            return eraserSystem.TryEraseByColorFromWorldRay(ray, maxDistance, targetColor, out relativePosition, out worldPosition, justCheckLowestRow, maxParticlesToErasePerClick, settings.emptyCellColor, settings.maxEraserGuides);
        }

        public List<Vector3> GetEraserMinYInClustersWorldPositions(int numberOfClusters = 4, int safeGridDistance = 0)
        {
            if (eraserSystem == null || grid == null || settings == null) return new List<Vector3>();

            System.Action<Vector3, Vector3, List<Vector3>> debugDraw = null;
            if (settings.enableEraserZoneDebug)
            {
                debugDraw = (centroid, lowest, points) => SandDebugVisualizer.DrawClusterDebug(centroid, lowest, points, displayRenderer.transform);
            }

            return SandClusterAnalyzer.GetEraserMinYInClustersWorldPositions(
                new List<Vector2>(eraserSystem.EraserGuides),
                numberOfClusters,
                (float)safeGridDistance,
                0.5f,
                grid.Width,
                grid.Height,
                displayRenderer,
                debugDraw
            );
        }

        public void ClearEraserQueueAndGuides()
        {
            if (eraserSystem != null)
            {
                eraserSystem.ClearQueue();
                eraserSystem.ClearGuides();
            }
        }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || !isInitialized || settings == null || !settings.enableEraserZoneDebug) return;

            SandDebugVisualizer.DrawEraserZoneDebugVisuals(
                new List<Vector2>(eraserSystem.EraserGuides),
                grid.Width,
                grid.Height,
                displayRenderer,
                Color.red,
                Color.yellow,
                Color.blue,
                Color.white,
                0.03f,
                0.2f,
                1.4f
            );
        }
    }
}


