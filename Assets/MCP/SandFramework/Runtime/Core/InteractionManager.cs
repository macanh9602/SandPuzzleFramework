using UnityEngine;
using System.Collections.Generic;
using MCP.SandFramework.Runtime;

namespace MCP.SandFramework.Runtime
{
    public class InteractionManager
    {
        private SandGrid grid;
        private MeshRenderer displayRenderer;
        private int eraseBrushRadius;
        private int upscaleMultiplier;
        private byte eraseColorMatchThreshold;

        // Cache to avoid List<int> allocation every ray cast
        private List<int> cachedResultList = new List<int>(256);

        public InteractionManager(SandGrid grid, MeshRenderer displayRenderer, int brushRadius, byte colorThreshold, int upscale = 1)
        {
            this.grid = grid;
            this.displayRenderer = displayRenderer;
            this.eraseBrushRadius = brushRadius;
            this.upscaleMultiplier = Mathf.Max(1, upscale);
            this.eraseColorMatchThreshold = colorThreshold;
        }

        public List<int> GetIndicesToEraseFromWorldRay(Ray ray, float maxDistance, bool justCheckLowestRow = false)
        {
            cachedResultList.Clear();
            if (grid == null || !grid.IsCreated || displayRenderer == null) return cachedResultList;
            if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance)) return cachedResultList;
            if (!IsDisplayHit(hit)) return cachedResultList;

            Vector2 textureCoord = new Vector2(hit.textureCoord.x, justCheckLowestRow ? 0 : hit.textureCoord.y);

            int px = (int)(textureCoord.x * grid.Width);
            int py = (int)(textureCoord.y * grid.Height);
            int scaledRadius = eraseBrushRadius * upscaleMultiplier;

            for (int x = -scaledRadius; x <= scaledRadius; x++)
            {
                for (int y = -scaledRadius; y <= scaledRadius; y++)
                {
                    int index = grid.GetIndex(px + x, py + y);
                    if (index >= 0) cachedResultList.Add(index);
                }
            }
            return cachedResultList;
        }

        public void SetBrushRadius(int radius)
        {
            eraseBrushRadius = radius;
        }

        /// <summary>
        /// Update color match threshold.
        /// </summary>
        public void SetColorThreshold(byte threshold)
        {
            eraseColorMatchThreshold = threshold;
        }


        private bool TryMapUvToDisplayWorld(Vector2 uv, out Vector3 worldPosition)
        {
            worldPosition = Vector3.zero;
            if (displayRenderer == null)
                return false;

            MeshFilter meshFilter = displayRenderer.GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null)
                return false;

            Bounds localBounds = meshFilter.sharedMesh.bounds;
            Vector3 localPoint = new Vector3(
                Mathf.Lerp(localBounds.min.x, localBounds.max.x, uv.x),
                Mathf.Lerp(localBounds.min.y, localBounds.max.y, uv.y),
                localBounds.center.z
            );

            worldPosition = displayRenderer.transform.TransformPoint(localPoint);
            return true;
        }

        // public List<int> GetIndicesByColorFromWorldRay(
        //     Ray ray,
        //     float maxDistance,
        //     Color32 targetColor,
        //     out Vector2 relativePosition,
        //     out Vector3 worldPosition,
        //     bool justCheckLowestRow = false)
        // {
        //     relativePosition = Vector2.zero;
        //     worldPosition = Vector3.zero;
        //     cachedResultList.Clear();

        //     if (grid == null || !grid.IsCreated || displayRenderer == null) return cachedResultList;
        //     if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance)) return cachedResultList;
        //     if (!IsDisplayHit(hit)) return cachedResultList;

        //     relativePosition = new Vector2(hit.textureCoord.x, justCheckLowestRow ? 0 : hit.textureCoord.y);

        //     if (!justCheckLowestRow) worldPosition = hit.point;
        //     else TryMapUvToDisplayWorld(relativePosition, out worldPosition);

        //     int px = (int)(relativePosition.x * grid.Width);
        //     int py = (int)(relativePosition.y * grid.Height);
        //     int scaledRadius = eraseBrushRadius * upscaleMultiplier;

        //     for (int x = -scaledRadius; x <= scaledRadius; x++)
        //     {
        //         for (int y = -scaledRadius; y <= scaledRadius; y++)
        //         {
        //             int index = grid.GetIndex(px + x, py + y);
        //             if (index < 0) continue;

        //             Particle particle = grid.GetParticleByIndex(index);
        //             if (IsColorSimilar(particle.Color, targetColor, eraseColorMatchThreshold))
        //             {
        //                 cachedResultList.Add(index);
        //             }
        //         }
        //     }
        //     return cachedResultList;
        // }

        public List<int> GetIndicesByColorFromWorldRay(
            Ray ray,
            float maxDistance,
            Color32 targetColor,
            out Vector2 relativePosition,
            out Vector3 worldPosition,
            bool justCheckLowestRow = false)
        {
            relativePosition = Vector2.zero;
            worldPosition = Vector3.zero;
            cachedResultList.Clear();

            if (grid == null || !grid.IsCreated || displayRenderer == null) return cachedResultList;
            if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance)) return cachedResultList;
            if (!IsDisplayHit(hit)) return cachedResultList;

            // 1. Tính toán điểm neo ban đầu
            Vector2 anchorRelativePosition = new Vector2(hit.textureCoord.x, justCheckLowestRow ? 0 : hit.textureCoord.y);

            int px = (int)(anchorRelativePosition.x * grid.Width);
            int py = (int)(anchorRelativePosition.y * grid.Height);
            int scaledRadius = eraseBrushRadius * upscaleMultiplier;

            long sumX = 0;
            int minPy = int.MaxValue; // <-- THÊM MỚI: Biến lưu trữ hạt cát có Y thấp nhất (đáy lỗ)

            // 2. Quét để tìm các hạt cát hợp lệ trong Radius
            for (int x = -scaledRadius; x <= scaledRadius; x++)
            {
                for (int y = -scaledRadius; y <= scaledRadius; y++)
                {
                    int currentPx = px + x;
                    int currentPy = py + y;
                    int index = grid.GetIndex(currentPx, currentPy);
                    if (index < 0) continue;

                    Particle particle = grid.GetParticleByIndex(index);
                    if (IsColorSimilar(particle.Color, targetColor, eraseColorMatchThreshold))
                    {
                        cachedResultList.Add(index);
                        sumX += currentPx;

                        // <-- THÊM MỚI: Cập nhật lại Y thấp nhất thay vì cộng dồn sumY
                        if (currentPy < minPy)
                        {
                            minPy = currentPy;
                        }
                    }
                }
            }

            // 3. Tính toán lại relativePosition
            if (cachedResultList.Count > 0)
            {
                // X: Vẫn lấy trung bình để fx nằm ngay chính giữa chiều ngang của lỗ
                float avgPx = (float)sumX / cachedResultList.Count;

                // Y: ÉP XUỐNG LẤY ĐIỂM THẤP NHẤT THỰC SỰ ĐÃ XÓA
                relativePosition = new Vector2(avgPx / grid.Width, (float)minPy / grid.Height);

                TryMapUvToDisplayWorld(relativePosition, out worldPosition);
            }
            else
            {
                relativePosition = anchorRelativePosition;
                if (!justCheckLowestRow) worldPosition = hit.point;
                else TryMapUvToDisplayWorld(relativePosition, out worldPosition);
            }

            return cachedResultList;
        }

        private bool IsColorSimilar(Color32 a, Color32 b, byte threshold)
        {
            return Mathf.Abs(a.r - b.r) < threshold &&
                   Mathf.Abs(a.g - b.g) < threshold &&
                   Mathf.Abs(a.b - b.b) < threshold;
        }

        private bool IsDisplayHit(RaycastHit hit)
        {
            return hit.collider != null && (hit.collider.transform == displayRenderer.transform || hit.collider.GetComponentInParent<MeshRenderer>() == displayRenderer);
        }
    }
}

