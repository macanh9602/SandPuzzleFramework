using UnityEngine;
using SandJob.Data;
using SandJob.Management;
using SandJob.Entities.Domain;
using SandJob.Entities.Visual;
using System.Collections.Generic;

namespace SandJob.Boostrap
{
    public class SandSimulation : MonoBehaviour
    {
        #region References & Settings
        [Header("Core References")]
        [SerializeField] private MeshRenderer displayRenderer;
        [SerializeField] private SimulationSettings settings;
        [SerializeField] private SandDataAsset sandData;

        [Header("Delayed Eraser Settings")]
        [SerializeField] private bool useDelayedErasing = true;
        [Tooltip("Số lượng hạt cát tối đa sẽ bị xóa trong mỗi khung hình (frame)")]
        [SerializeField, Min(1)] private int particlesPerFrame = 200;
        #endregion

        #region Runtime State
        [SerializeField] private int particleCount;
        [SerializeField] private List<ColorStat> displayColorStats;

        [Header("Debug Visuals")]
        [SerializeField] private Color eraserZoneLeftColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color eraserZoneCenterColor = new Color(1f, 0.9f, 0.2f, 1f);
        [SerializeField] private Color eraserZoneRightColor = new Color(0.2f, 0.75f, 1f, 1f);
        [SerializeField] private Color eraserZoneBoundaryColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        [SerializeField, Min(0.001f)] private float eraserZoneMarkerSize = 0.03f;
        [SerializeField, Range(0.05f, 1f)] private float eraserGuideOldAlpha = 0.2f;
        [SerializeField, Min(1f)] private float newestGuideSizeMultiplier = 1.4f;

        [Header("Mouse Color Eraser")]
        [SerializeField] private bool enableMouseColorEraser;
        [SerializeField] private Camera mouseEraserCamera;
        [SerializeField, Range(0, 2)] private int mouseEraserButton = 0;
        [SerializeField, Min(0.1f)] private float mouseEraserMaxDistance = 100f;
        [SerializeField, Min(0)] private int mouseEraserColorStatIndex;
        [SerializeField] private bool mouseEraserJustCheckLowestRow = true;
        #endregion

        #region Core Modules
        private SandGrid grid;
        private SimulationProcessor simulationProcessor;
        private SandRenderer gridRenderer;
        private ColorStatsTracker colorStats;
        private InteractionManager interactionManager;
        private DebugTools debugTools;

        private readonly Queue<int> pendingEraseIndices = new Queue<int>();
        private readonly HashSet<int> indicesInQueue = new HashSet<int>();

        private readonly List<Vector2> eraserGuides = new List<Vector2>();
        #endregion

        #region Properties
        public SandDataAsset SandData => sandData;
        public MeshRenderer DisplayRenderer => displayRenderer;
        public IReadOnlyList<ColorStat> DisplayColorStats => displayColorStats;
        #endregion

        void Start()
        {
            if (displayRenderer == null)
            {
                Debug.LogError("[SandSimulation] Missing displayRenderer");
                enabled = false;
                return;
            }

            if (settings == null)
            {
                Debug.LogWarning("[SandSimulation] No SimulationSettings assigned, creating default");
                settings = ScriptableObject.CreateInstance<SimulationSettings>();
            }

            if (!Init(sandData)) enabled = false;
        }

        public bool Init(SandDataAsset inputData)
        {
            if (inputData == null || !inputData.IsValid)
            {
                Debug.LogError("[SandSimulation] SandDataAsset is null or invalid");
                return false;
            }

            sandData = inputData;
            if (grid != null) grid.Dispose();
            if (gridRenderer != null) gridRenderer.Dispose();

            int width = inputData.Width;
            int height = inputData.Height;

            grid = new SandGrid(width, height);
            for (int i = 0; i < inputData.Particles.Length; i++)
                grid.SetParticleByIndex(i, inputData.Particles[i]);

            simulationProcessor = new SimulationProcessor(grid, settings.diagonalSlideChancePercent, settings.randomizeScanDirection, settings.randomSeed, settings.suctionRadius, settings.suctionStrength);
            gridRenderer = new SandRenderer(displayRenderer, grid, width, height, settings.enableNoiseColorOnVisual, settings.defaultNoiseColorRatio, settings.noiseColorDarkenPercent, settings.noiseColorLightenPercent);
            colorStats = new ColorStatsTracker(grid, settings.colorStatsTolerance);

            int interactionUpscale = Mathf.Max(1, inputData.BakedUpscaleMultiplier);
            interactionManager = new InteractionManager(grid, displayRenderer, settings.eraseBrushRadius, settings.eraseColorMatchThreshold, interactionUpscale);
            debugTools = new DebugTools(grid, colorStats);

            displayColorStats = new List<ColorStat>(inputData.InitialColorStats);
            particleCount = inputData.TotalParticles;

            gridRenderer.RenderGrid(default);
            RefreshColorStatsIfDirty();

            return true;
        }

        void Update()
        {
            if (grid == null || !grid.IsCreated) return;

            //HandleMouseColorEraser();
            ProcessDelayedErasing();

            if (settings.enableDebugClearAllHotkey && Input.GetKeyDown(settings.debugClearAllKey))
            {
                ClearAll();
                return;
            }

            RunSimulationStep();
        }

        private void ProcessDelayedErasing()
        {
            if (pendingEraseIndices.Count == 0) return;

            int toProcess = useDelayedErasing ? particlesPerFrame : pendingEraseIndices.Count;
            int count = 0;

            while (pendingEraseIndices.Count > 0 && count < toProcess)
            {
                int index = pendingEraseIndices.Dequeue();
                indicesInQueue.Remove(index);

                grid.SetParticleByIndex(index, SandGrid.CreateEmptyParticle(settings.emptyCellColor));
                count++;
            }

            if (count > 0) colorStats.ColorStatsDirty = true;
        }

        private void RunSimulationStep()
        {
            Unity.Collections.NativeArray<Vector2> eraserGuidesNative = BuildEraserGuidesNative();
            bool gridChanged = simulationProcessor.Simulate(settings.simulationSubsteps, (uint)Time.frameCount, eraserGuidesNative, settings.enableEraserZoneDebug, out var gridChangedRef);

            if (eraserGuidesNative.IsCreated) eraserGuidesNative.Dispose();

            //DrawEraserZoneDebugVisuals();
            gridRenderer.RenderGrid(default);

            if (gridChanged) colorStats.ColorStatsDirty = true;

            if (settings.enableLiveColorStats && colorStats.ColorStatsDirty)
            {
                colorStats.UpdateStats();
                displayColorStats = colorStats.ColorStats;
            }

            particleCount = colorStats.RemainingParticles;
            gridChangedRef.Dispose();
        }

        void OnDestroy()
        {
            grid?.Dispose();
            gridRenderer?.Dispose();
            colorStats?.Dispose();
        }

        #region Public API

        public List<Vector3> GetEraserMinYInClustersWorldPositions(int numberOfClusters, float minWorldDistance = 0f)
        {
            List<Vector3> result = new List<Vector3>();

            if (eraserGuides == null || eraserGuides.Count == 0 || numberOfClusters <= 0)
                return result;

            // --- BƯỚC 1: LỌC CÁC ĐIỂM TRONG BÁN KÍNH AN TOÀN ---
            Vector2 currentCenter = eraserGuides[eraserGuides.Count - 1];
            int upscale = sandData != null ? Mathf.Max(1, sandData.BakedUpscaleMultiplier) : 1;
            int radius = settings != null ? settings.eraseBrushRadius : 2;
            float safeGridDistance = radius * upscale * 4f;

            List<Vector2> validGuides = new List<Vector2>();
            foreach (var guide in eraserGuides)
            {
                if (Vector2.Distance(guide, currentCenter) <= safeGridDistance)
                {
                    validGuides.Add(guide);
                }
            }

            if (validGuides.Count <= numberOfClusters)
            {
                foreach (var guide in validGuides)
                {
                    if (TryMapGridPointToWorld(guide, out Vector3 wp)) result.Add(wp);
                }
                return minWorldDistance > 0 ? MergeCloseClusters(result, minWorldDistance) : result;
            }

            // --- BƯỚC 2: Khởi tạo Tâm (Centroids) ban đầu để gom nhóm ---
            Vector2[] centroids = new Vector2[numberOfClusters];
            for (int i = 0; i < numberOfClusters; i++) centroids[i] = validGuides[i];

            int[] assignments = new int[validGuides.Count];
            int maxIterations = 20;

            // --- BƯỚC 3: Chạy K-Means để chia vùng (Phân cụm) ---
            for (int iter = 0; iter < maxIterations; iter++)
            {
                bool changed = false;
                for (int i = 0; i < validGuides.Count; i++)
                {
                    float minDist = float.MaxValue;
                    int bestCluster = 0;
                    for (int k = 0; k < numberOfClusters; k++)
                    {
                        float distSq = (validGuides[i] - centroids[k]).sqrMagnitude;
                        if (distSq < minDist)
                        {
                            minDist = distSq;
                            bestCluster = k;
                        }
                    }
                    if (assignments[i] != bestCluster)
                    {
                        assignments[i] = bestCluster;
                        changed = true;
                    }
                }
                if (!changed) break;

                Vector2[] newCentroids = new Vector2[numberOfClusters];
                int[] counts = new int[numberOfClusters];
                for (int i = 0; i < validGuides.Count; i++)
                {
                    int cluster = assignments[i];
                    newCentroids[cluster] += validGuides[i];
                    counts[cluster]++;
                }
                for (int k = 0; k < numberOfClusters; k++)
                {
                    if (counts[k] > 0) centroids[k] = newCentroids[k] / counts[k];
                    else
                    {
                        centroids[k] = validGuides[UnityEngine.Random.Range(0, validGuides.Count)];
                        changed = true;
                    }
                }
            }

            // --- BƯỚC 4: TÌM ĐIỂM CÓ Y THẤP NHẤT TRONG MỖI VÙNG (KÈM DEBUG VISUAL) ---
            Vector2[] lowestPoints = new Vector2[numberOfClusters];
            bool[] hasPoints = new bool[numberOfClusters];

            // Khởi tạo mảng lưu danh sách các điểm thuộc từng vùng để vẽ Debug
            List<Vector2>[] clusterPoints = new List<Vector2>[numberOfClusters];
            for (int i = 0; i < numberOfClusters; i++) clusterPoints[i] = new List<Vector2>();

            for (int i = 0; i < validGuides.Count; i++)
            {
                int clusterIndex = assignments[i];
                clusterPoints[clusterIndex].Add(validGuides[i]); // Thêm điểm vào cụm tương ứng

                if (!hasPoints[clusterIndex])
                {
                    lowestPoints[clusterIndex] = validGuides[i];
                    hasPoints[clusterIndex] = true;
                }
                else if (validGuides[i].y < lowestPoints[clusterIndex].y)
                {
                    lowestPoints[clusterIndex] = validGuides[i];
                }
            }

            // --- BƯỚC 5: VẼ DEBUG VÀ TRẢ VỀ ---
            List<Vector3> rawWorldPositions = new List<Vector3>();
            for (int k = 0; k < numberOfClusters; k++)
            {
                if (hasPoints[k] && TryMapGridPointToWorld(lowestPoints[k], out Vector3 lowestWp))
                {
                    rawWorldPositions.Add(lowestWp);

                    // ==========================================
                    // DRAW DEBUG VISUALIZATION TRONG SCENE VIEW
                    // ==========================================
                    TryMapGridPointToWorld(centroids[k], out Vector3 centroidWp);

                    // 1. Vẽ chữ thập VÀNG tại TÂM (Centroid)
                    DrawDebugCross(centroidWp, 0.03f, Color.yellow);

                    // 2. Vẽ chữ thập ĐỎ tại điểm THẤP NHẤT (Lowest Y)
                    DrawDebugCross(lowestWp, 0.03f, Color.red);

                    // 3. Nối điểm TÂM xuống điểm THẤP NHẤT bằng tia màu TÍM (để xem độ lệch)
                    Debug.DrawLine(centroidWp, lowestWp, Color.magenta, 0.2f);

                    // 4. Tìm và vẽ ranh giới của Vùng (Đa giác màu XANH LƠ - Cyan)
                    List<Vector3> worldClusterPoints = new List<Vector3>();
                    foreach (Vector2 p in clusterPoints[k])
                    {
                        if (TryMapGridPointToWorld(p, out Vector3 wp)) worldClusterPoints.Add(wp);
                    }

                    if (worldClusterPoints.Count > 2)
                    {
                        List<Vector3> hull = GetConvexHull(worldClusterPoints);
                        for (int i = 0; i < hull.Count; i++)
                        {
                            Vector3 p1 = hull[i];
                            Vector3 p2 = hull[(i + 1) % hull.Count];
                            Debug.DrawLine(p1, p2, Color.cyan, 0.2f); // Nối các điểm ngoài cùng
                        }
                    }
                    else if (worldClusterPoints.Count == 2)
                    {
                        Debug.DrawLine(worldClusterPoints[0], worldClusterPoints[1], Color.cyan, 0.2f);
                    }
                }
            }

            return minWorldDistance > 0 ? MergeCloseClusters(rawWorldPositions, minWorldDistance) : rawWorldPositions;
        }

        // Hàm phụ trợ dùng để gộp điểm
        private List<Vector3> MergeCloseClusters(List<Vector3> positions, float minDistance)
        {
            List<Vector3> mergedPositions = new List<Vector3>();

            foreach (Vector3 pos in positions)
            {
                bool isTooClose = false;
                for (int i = 0; i < mergedPositions.Count; i++)
                {
                    if (Vector3.Distance(pos, mergedPositions[i]) < minDistance)
                    {
                        // Lấy trung bình cộng của 2 điểm để tìm ra điểm cân bằng giữa chúng
                        mergedPositions[i] = (mergedPositions[i] + pos) / 2f;
                        isTooClose = true;
                        break;
                    }
                }

                if (!isTooClose)
                {
                    mergedPositions.Add(pos);
                }
            }

            return mergedPositions;
        }

        public bool TryEraseFromWorldRay(Ray ray, float maxDistance, bool justCheckLowestRow = false)
        {
            if (interactionManager == null || grid == null || !grid.IsCreated) return false;

            List<int> indices = interactionManager.GetIndicesToEraseFromWorldRay(ray, maxDistance, justCheckLowestRow);

            foreach (int idx in indices)
            {
                if (indicesInQueue.Add(idx)) pendingEraseIndices.Enqueue(idx);
            }

            return indices.Count > 0;
        }

        public int TryEraseByColorFromWorldRay(Ray ray, float maxDistance, Color32 targetColor, out Vector2 relativePosition, out Vector3 worldPosition, bool justCheckLowestRow = false, int maxParticlesToErase = -1)
        {
            relativePosition = Vector2.zero;
            worldPosition = Vector3.zero;

            if (interactionManager == null || grid == null || !grid.IsCreated) return 0;

            List<int> indices = interactionManager.GetIndicesByColorFromWorldRay(ray, maxDistance, targetColor, out relativePosition, out worldPosition, justCheckLowestRow);
            int actuallyErasedCount = 0; // Thêm biến đếm
            foreach (int idx in indices)
            {
                Particle p = grid.GetParticleByIndex(idx);
                if (!p.IsEmpty)
                {
                    grid.SetParticleByIndex(idx, SandGrid.CreateEmptyParticle(settings.emptyCellColor));
                    actuallyErasedCount++;

                    if (indicesInQueue.Contains(idx))
                    {
                        indicesInQueue.Remove(idx);
                    }

                    if (maxParticlesToErase > 0 && actuallyErasedCount >= maxParticlesToErase)
                    {
                        break;
                    }
                }
            }

            if (actuallyErasedCount > 0)
            {
                PushEraserGuide(relativePosition);
                colorStats.ColorStatsDirty = true;
            }

            return actuallyErasedCount;
        }

        [ContextMenu("Clear All")]
        public void ClearAll()
        {
            pendingEraseIndices.Clear();
            indicesInQueue.Clear();
            debugTools.ClearAllParticles(settings.emptyCellColor);
            gridRenderer.RenderGrid(default);
        }

        [ContextMenu("Update Color Stats")]
        public void UpdateColorStats() => debugTools.ForceStatsUpdate();

        public int GetRemainingCountForColor(Color32 targetColor, bool refreshIfDirty = true)
        {
            if (refreshIfDirty) RefreshColorStatsIfDirty();
            if (displayColorStats == null) return 0;

            byte threshold = settings != null ? settings.eraseColorMatchThreshold : (byte)0;
            int remainingCount = 0;
            foreach (var stat in displayColorStats)
            {
                if (IsColorSimilar(stat.color, targetColor, threshold)) remainingCount += stat.count;
            }
            return remainingCount;
        }
        #endregion

        #region Helpers
        private void RefreshColorStatsIfDirty()
        {
            if (colorStats == null || !colorStats.ColorStatsDirty) return;
            colorStats.UpdateStats();
            displayColorStats = colorStats.ColorStats;
            particleCount = colorStats.RemainingParticles;
        }

        private static bool IsColorSimilar(Color32 a, Color32 b, byte threshold)
        {
            return Mathf.Abs(a.r - b.r) < threshold && Mathf.Abs(a.g - b.g) < threshold && Mathf.Abs(a.b - b.b) < threshold;
        }

        private void HandleMouseColorEraser()
        {
            if (!enableMouseColorEraser || !Input.GetMouseButton(mouseEraserButton)) return;

            if (sandData != null && sandData.InitialColorStats != null && sandData.InitialColorStats.Count > 0)
            {
                int safeIndex = Mathf.Clamp(mouseEraserColorStatIndex, 0, sandData.InitialColorStats.Count - 1);
                Color32 targetColor = sandData.InitialColorStats[safeIndex].color;

                Camera targetCamera = mouseEraserCamera != null ? mouseEraserCamera : Camera.main;
                if (targetCamera == null) return;

                Ray mouseRay = targetCamera.ScreenPointToRay(Input.mousePosition);
                TryEraseByColorFromWorldRay(mouseRay, mouseEraserMaxDistance, targetColor, out _, out _, mouseEraserJustCheckLowestRow);
            }
        }
        #endregion

        #region Debug & Gizmos
        // --- CÁC HÀM PHỤ TRỢ DEBUG CONVEX HULL ---
        private List<Vector3> GetConvexHull(List<Vector3> points)
        {
            if (points.Count <= 3) return points;

            List<Vector3> hull = new List<Vector3>();
            int l = 0;
            for (int i = 1; i < points.Count; i++)
                if (points[i].x < points[l].x) l = i;

            int p = l, q;
            int safetyCounter = 0; // THÊM BỘ ĐẾM AN TOÀN
            int maxIterations = points.Count * 2; // Giới hạn số lần lặp

            do
            {
                hull.Add(points[p]);
                q = (p + 1) % points.Count;
                for (int i = 0; i < points.Count; i++)
                {
                    if (Orientation(points[p], points[i], points[q]) == 2)
                        q = i;
                }
                p = q;

                // KIỂM TRA THOÁT HIỂM
                safetyCounter++;
                if (safetyCounter > maxIterations)
                {
                    Debug.LogWarning("[SandSimulation] Convex Hull infinite loop prevented!");
                    break;
                }

            } while (p != l);

            return hull;
        }

        private int Orientation(Vector3 p, Vector3 q, Vector3 r)
        {
            float val = (q.y - p.y) * (r.x - q.x) - (q.x - p.x) * (r.y - q.y);
            if (Mathf.Abs(val) < 0.0001f) return 0;
            return (val > 0) ? 1 : 2;
        }
        private void PushEraserGuide(Vector2 relativePosition)
        {
            if (grid == null || !grid.IsCreated) return;
            float maxX = grid.Width - 1;
            float maxY = grid.Height - 1;
            Vector2 gridPosition = new Vector2(Mathf.Clamp(relativePosition.x * maxX, 0f, maxX), Mathf.Clamp(relativePosition.y * maxY, 0f, maxY));
            eraserGuides.Add(gridPosition);
            int maxGuides = settings != null ? Mathf.Max(1, settings.maxEraserGuides) : 8;
            if (eraserGuides.Count > maxGuides) eraserGuides.RemoveRange(0, eraserGuides.Count - maxGuides);
        }

        private Unity.Collections.NativeArray<Vector2> BuildEraserGuidesNative()
        {
            if (eraserGuides.Count == 0) return default;
            var nativeGuides = new Unity.Collections.NativeArray<Vector2>(eraserGuides.Count, Unity.Collections.Allocator.TempJob);
            for (int i = 0; i < eraserGuides.Count; i++) nativeGuides[i] = eraserGuides[i];
            return nativeGuides;
        }

        private void DrawEraserZoneDebugVisuals()
        {
            if (settings == null || !settings.enableEraserZoneDebug)
            {
                return;
            }

            if (displayRenderer == null || grid == null || !grid.IsCreated || eraserGuides.Count == 0)
            {
                return;
            }

            float maxX = Mathf.Max(0f, grid.Width - 1);
            float maxY = Mathf.Max(0f, grid.Height - 1);
            float leftBoundary = maxX / 3f;
            float rightBoundary = maxX * 2f / 3f;

            if (TryMapGridPointToWorld(new Vector2(leftBoundary, 0f), out Vector3 leftBottom)
                && TryMapGridPointToWorld(new Vector2(leftBoundary, maxY), out Vector3 leftTop)
                && TryMapGridPointToWorld(new Vector2(rightBoundary, 0f), out Vector3 rightBottom)
                && TryMapGridPointToWorld(new Vector2(rightBoundary, maxY), out Vector3 rightTop))
            {
                Debug.DrawLine(leftBottom, leftTop, eraserZoneBoundaryColor, 0f, true);
                Debug.DrawLine(rightBottom, rightTop, eraserZoneBoundaryColor, 0f, true);
            }

            Vector3 previousWorld = Vector3.zero;
            bool hasPrevious = false;
            Color previousColor = Color.white;
            int lastIndex = eraserGuides.Count - 1;

            for (int i = 0; i < eraserGuides.Count; i++)
            {
                Vector2 point = eraserGuides[i];
                if (!TryMapGridPointToWorld(point, out Vector3 worldPoint))
                {
                    continue;
                }

                Color zoneColor = GetZoneDebugColor(point.x, leftBoundary, rightBoundary);
                float t = lastIndex > 0 ? (float)i / lastIndex : 1f;
                float alpha = Mathf.Lerp(eraserGuideOldAlpha, 1f, t);
                zoneColor.a *= alpha;

                float markerSize = eraserZoneMarkerSize;
                if (i == lastIndex)
                {
                    markerSize *= newestGuideSizeMultiplier;
                }

                DrawDebugCross(worldPoint, markerSize, zoneColor);

                if (hasPrevious)
                {
                    Color trailColor = Color.Lerp(previousColor, zoneColor, 0.5f);
                    Debug.DrawLine(previousWorld, worldPoint, trailColor, 0f, true);
                }

                previousWorld = worldPoint;
                previousColor = zoneColor;
                hasPrevious = true;
            }
        }

        private Color GetZoneDebugColor(float x, float left, float right) => (x < left) ? eraserZoneLeftColor : (x > right) ? eraserZoneRightColor : eraserZoneCenterColor;

        private void DrawDebugCross(Vector3 center, float size, Color color)
        {
            Vector3 right = displayRenderer.transform.right * size;
            Vector3 up = displayRenderer.transform.up * size;
            Debug.DrawLine(center - right, center + right, color);
            Debug.DrawLine(center - up, center + up, color);
        }

        private bool TryMapGridPointToWorld(Vector2 gridPoint, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;
            MeshFilter mf = displayRenderer.GetComponent<MeshFilter>();
            if (mf == null) return false;
            float u = Mathf.Clamp01(gridPoint.x / (grid.Width - 1));
            float v = Mathf.Clamp01(gridPoint.y / (grid.Height - 1));
            Bounds b = mf.sharedMesh.bounds;
            Vector3 local = new Vector3(Mathf.Lerp(b.min.x, b.max.x, u), Mathf.Lerp(b.min.y, b.max.y, v), b.center.z);
            worldPoint = displayRenderer.transform.TransformPoint(local);
            return true;
        }
        #endregion
    }
}