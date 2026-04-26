using System.Collections.Generic;
using UnityEngine;

namespace MCP.SandFramework.Runtime.Core
{
    public static class SandClusterAnalyzer
    {
        public static List<Vector3> GetEraserMinYInClustersWorldPositions(
            List<Vector2> eraserGuides, 
            int numberOfClusters, 
            float safeGridDistance,
            float minWorldDistance,
            int gridWidth,
            int gridHeight,
            MeshRenderer displayRenderer,
            System.Action<Vector3, Vector3, List<Vector3>> debugDrawCallback = null)
        {
            List<Vector3> result = new List<Vector3>();

            if (eraserGuides == null || eraserGuides.Count == 0 || numberOfClusters <= 0)
                return result;

            Vector2 currentCenter = eraserGuides[eraserGuides.Count - 1];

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
                    if (SandCoordinateMapper.TryMapGridPointToWorld(guide, gridWidth, gridHeight, displayRenderer, out Vector3 wp)) 
                        result.Add(wp);
                }
                return minWorldDistance > 0 ? MergeCloseClusters(result, minWorldDistance) : result;
            }

            // K-Means Initialization
            Vector2[] centroids = new Vector2[numberOfClusters];
            for (int i = 0; i < numberOfClusters; i++) centroids[i] = validGuides[i];

            int[] assignments = new int[validGuides.Count];
            int maxIterations = 20;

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
                        centroids[k] = validGuides[Random.Range(0, validGuides.Count)];
                        changed = true;
                    }
                }
            }

            Vector2[] lowestPoints = new Vector2[numberOfClusters];
            bool[] hasPoints = new bool[numberOfClusters];
            List<Vector2>[] clusterPoints = new List<Vector2>[numberOfClusters];
            for (int i = 0; i < numberOfClusters; i++) clusterPoints[i] = new List<Vector2>();

            for (int i = 0; i < validGuides.Count; i++)
            {
                int clusterIndex = assignments[i];
                clusterPoints[clusterIndex].Add(validGuides[i]); 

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

            List<Vector3> rawWorldPositions = new List<Vector3>();
            for (int k = 0; k < numberOfClusters; k++)
            {
                if (hasPoints[k] && SandCoordinateMapper.TryMapGridPointToWorld(lowestPoints[k], gridWidth, gridHeight, displayRenderer, out Vector3 lowestWp))
                {
                    rawWorldPositions.Add(lowestWp);

                    if (debugDrawCallback != null)
                    {
                        SandCoordinateMapper.TryMapGridPointToWorld(centroids[k], gridWidth, gridHeight, displayRenderer, out Vector3 centroidWp);
                        List<Vector3> worldClusterPoints = new List<Vector3>();
                        foreach (Vector2 p in clusterPoints[k])
                        {
                            if (SandCoordinateMapper.TryMapGridPointToWorld(p, gridWidth, gridHeight, displayRenderer, out Vector3 wp)) 
                                worldClusterPoints.Add(wp);
                        }
                        debugDrawCallback(centroidWp, lowestWp, worldClusterPoints);
                    }
                }
            }

            return minWorldDistance > 0 ? MergeCloseClusters(rawWorldPositions, minWorldDistance) : rawWorldPositions;
        }

        private static List<Vector3> MergeCloseClusters(List<Vector3> positions, float minDistance)
        {
            List<Vector3> mergedPositions = new List<Vector3>();
            foreach (Vector3 pos in positions)
            {
                bool isTooClose = false;
                for (int i = 0; i < mergedPositions.Count; i++)
                {
                    if (Vector3.Distance(pos, mergedPositions[i]) < minDistance)
                    {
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

        public static List<Vector3> GetConvexHull(List<Vector3> points)
        {
            if (points.Count <= 3) return points;

            List<Vector3> hull = new List<Vector3>();
            int l = 0;
            for (int i = 1; i < points.Count; i++)
                if (points[i].x < points[l].x) l = i;

            int p = l, q;
            int safetyCounter = 0; 
            int maxIterations = points.Count * 2; 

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

                safetyCounter++;
                if (safetyCounter > maxIterations)
                {
                    Debug.LogWarning("[SandClusterAnalyzer] Convex Hull infinite loop prevented!");
                    break;
                }

            } while (p != l);

            return hull;
        }

        private static int Orientation(Vector3 p, Vector3 q, Vector3 r)
        {
            float val = (q.y - p.y) * (r.x - q.x) - (q.x - p.x) * (r.y - q.y);
            if (Mathf.Abs(val) < 0.0001f) return 0;
            return (val > 0) ? 1 : 2;
        }
    }
}
