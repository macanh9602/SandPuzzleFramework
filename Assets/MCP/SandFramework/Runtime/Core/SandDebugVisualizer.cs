using System.Collections.Generic;
using UnityEngine;

namespace MCP.SandFramework.Runtime.Core
{
    public static class SandDebugVisualizer
    {
        public static void DrawEraserZoneDebugVisuals(
            List<Vector2> eraserGuides, 
            int gridWidth, 
            int gridHeight, 
            MeshRenderer displayRenderer,
            Color leftColor, Color centerColor, Color rightColor, Color boundaryColor,
            float markerSize, float oldAlpha, float newestSizeMultiplier)
        {
            if (displayRenderer == null || eraserGuides == null || eraserGuides.Count == 0)
                return;

            float maxX = Mathf.Max(0f, gridWidth - 1);
            float maxY = Mathf.Max(0f, gridHeight - 1);
            float leftBoundary = maxX / 3f;
            float rightBoundary = maxX * 2f / 3f;

            if (SandCoordinateMapper.TryMapGridPointToWorld(new Vector2(leftBoundary, 0f), gridWidth, gridHeight, displayRenderer, out Vector3 leftBottom)
                && SandCoordinateMapper.TryMapGridPointToWorld(new Vector2(leftBoundary, maxY), gridWidth, gridHeight, displayRenderer, out Vector3 leftTop)
                && SandCoordinateMapper.TryMapGridPointToWorld(new Vector2(rightBoundary, 0f), gridWidth, gridHeight, displayRenderer, out Vector3 rightBottom)
                && SandCoordinateMapper.TryMapGridPointToWorld(new Vector2(rightBoundary, maxY), gridWidth, gridHeight, displayRenderer, out Vector3 rightTop))
            {
                Debug.DrawLine(leftBottom, leftTop, boundaryColor, 0f, true);
                Debug.DrawLine(rightBottom, rightTop, boundaryColor, 0f, true);
            }

            Vector3 previousWorld = Vector3.zero;
            bool hasPrevious = false;
            Color previousColor = Color.white;
            int lastIndex = eraserGuides.Count - 1;

            for (int i = 0; i < eraserGuides.Count; i++)
            {
                Vector2 point = eraserGuides[i];
                if (!SandCoordinateMapper.TryMapGridPointToWorld(point, gridWidth, gridHeight, displayRenderer, out Vector3 worldPoint))
                {
                    continue;
                }

                Color zoneColor = (point.x < leftBoundary) ? leftColor : (point.x > rightBoundary) ? rightColor : centerColor;
                float t = lastIndex > 0 ? (float)i / lastIndex : 1f;
                float alpha = Mathf.Lerp(oldAlpha, 1f, t);
                zoneColor.a *= alpha;

                float size = markerSize;
                if (i == lastIndex) size *= newestSizeMultiplier;

                DrawDebugCross(worldPoint, size, zoneColor, displayRenderer.transform);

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

        public static void DrawDebugCross(Vector3 center, float size, Color color, Transform referenceTransform)
        {
            Vector3 right = referenceTransform.right * size;
            Vector3 up = referenceTransform.up * size;
            Debug.DrawLine(center - right, center + right, color);
            Debug.DrawLine(center - up, center + up, color);
        }
        
        public static void DrawClusterDebug(Vector3 centroidWp, Vector3 lowestWp, List<Vector3> worldClusterPoints, Transform referenceTransform)
        {
            DrawDebugCross(centroidWp, 0.03f, Color.yellow, referenceTransform);
            DrawDebugCross(lowestWp, 0.03f, Color.red, referenceTransform);
            Debug.DrawLine(centroidWp, lowestWp, Color.magenta, 0.2f);

            if (worldClusterPoints.Count > 2)
            {
                List<Vector3> hull = SandClusterAnalyzer.GetConvexHull(worldClusterPoints);
                for (int i = 0; i < hull.Count; i++)
                {
                    Vector3 p1 = hull[i];
                    Vector3 p2 = hull[(i + 1) % hull.Count];
                    Debug.DrawLine(p1, p2, Color.cyan, 0.2f); 
                }
            }
            else if (worldClusterPoints.Count == 2)
            {
                Debug.DrawLine(worldClusterPoints[0], worldClusterPoints[1], Color.cyan, 0.2f);
            }
        }
    }
}
