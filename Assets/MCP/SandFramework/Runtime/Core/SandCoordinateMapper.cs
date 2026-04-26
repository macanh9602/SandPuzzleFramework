using UnityEngine;

namespace MCP.SandFramework.Runtime.Core
{
    public static class SandCoordinateMapper
    {
        public static bool TryMapGridPointToWorld(Vector2 gridPoint, int gridWidth, int gridHeight, MeshRenderer displayRenderer, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;
            if (displayRenderer == null) return false;
            
            MeshFilter mf = displayRenderer.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            
            float u = Mathf.Clamp01(gridPoint.x / (gridWidth - 1));
            float v = Mathf.Clamp01(gridPoint.y / (gridHeight - 1));
            Bounds b = mf.sharedMesh.bounds;
            
            Vector3 local = new Vector3(Mathf.Lerp(b.min.x, b.max.x, u), Mathf.Lerp(b.min.y, b.max.y, v), b.center.z);
            worldPoint = displayRenderer.transform.TransformPoint(local);
            return true;
        }
    }
}
