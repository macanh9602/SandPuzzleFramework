using MCP.SandFramework.Runtime.Core;
using UnityEngine;
using MCP.SandFramework.Runtime;
using System.Collections.Generic;

namespace MCP.SandFramework.Runtime
{
    public class Bucket : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SandSimulationController sandSimulation;
        [SerializeField] private Transform firePoint;

        [Header("Fire Settings")]
        [SerializeField] private Vector3 localFireAxis = Vector3.forward;
        [SerializeField, Min(0.1f)] private float fireDistance = 50f;

        [Header("Color Erase")]
        [SerializeField] private bool eraseByColor = true;
        [SerializeField] private Color32 explicitTargetColor;
        [SerializeField] private bool useExplicitTargetColor = false;
        public int colorStatIndex = 0;

        [Header("Debug & Visuals")]
        [SerializeField] private bool drawDebugRay = true;
        [SerializeField] private Color debugRayColor = Color.red;
        [SerializeField] private Vector2 lastEraseRelativePosition;
        [SerializeField] private Vector3 lastEraseWorldPosition;
        [SerializeField] private LineRenderer optionalTrailRenderer;

        [Header("Eat Options")]
        [SerializeField, Min(1)] private int biteSize = 20;
        [SerializeField, Min(0.001f)] private float eatSpeed = 0.02f;
        [SerializeField, Min(1)] private int eatFxClusterCount = 3;

        private float timeDelayEating = 0f;
        public SandSimulationController SandSimulation => sandSimulation;
        public Vector3 LastEraseWorldPosition => lastEraseWorldPosition;
        public Color32 CurrentTargetColor { get; private set; }

        public void BindSimulation(SandSimulationController sim) { sandSimulation = sim; }
        public void SetEraseByColor(bool value) { eraseByColor = value; }
        public void SetBiteSize(int size) { biteSize = size; }
        public void SetEatSpeed(float speed) { eatSpeed = speed; }
        public void SetFireDistance(float dist) { fireDistance = dist; }

        public void SetTargetColor(Color32 color)
        {
            explicitTargetColor = color;
            useExplicitTargetColor = true;
            CurrentTargetColor = color;
        }

        public void UseColorStatIndex(int index)
        {
            colorStatIndex = index;
            useExplicitTargetColor = false;
        }

        void Start()
        {
            if (optionalTrailRenderer == null) optionalTrailRenderer = GetComponent<LineRenderer>();
        }

        void Update()
        {
            if (sandSimulation == null) return;

            Transform origin = firePoint != null ? firePoint : transform;
            Vector3 axis = localFireAxis.sqrMagnitude > 0.0001f ? localFireAxis.normalized : Vector3.forward;
            Vector3 direction = origin.TransformDirection(axis);
            Ray fireRay = new Ray(origin.position, direction);

            // Visual Trail Feedback
            if (optionalTrailRenderer != null)
            {
                optionalTrailRenderer.SetPosition(0, origin.position);
                optionalTrailRenderer.SetPosition(1, origin.position + direction * fireDistance);
            }

            if (drawDebugRay)
            {
                Debug.DrawRay(fireRay.origin, fireRay.direction * fireDistance, debugRayColor, 0f);
            }

            timeDelayEating += Time.deltaTime;
            if (timeDelayEating >= eatSpeed)
            {
                if (eraseByColor && TryGetTargetColor(out Color32 targetColor))
                {
                    CurrentTargetColor = targetColor;
                    int erasedCount = sandSimulation.TryEraseByColorFromWorldRay(
                        fireRay,
                        fireDistance,
                        targetColor,
                        out lastEraseRelativePosition,
                        out lastEraseWorldPosition,
                        true,
                        biteSize
                    );
                    if (erasedCount > 0)
                    {
                        List<Vector3> eatFxWorldPositions = sandSimulation.GetEraserMinYInClustersWorldPositions(Mathf.Max(1, eatFxClusterCount), 0);
                    }
                }
                else
                {
                    sandSimulation.TryEraseFromWorldRay(fireRay, fireDistance, true);
                    lastEraseWorldPosition = origin.position + direction * (fireDistance * 0.5f); // Approximation for visuals
                }
                timeDelayEating = 0;
            }
        }

        private bool TryGetTargetColor(out Color32 color)
        {
            color = default;
            if (useExplicitTargetColor)
            {
                color = explicitTargetColor;
                return true;
            }

            SandDataAsset data = sandSimulation != null ? sandSimulation.SandData : null;
            if (data == null) return false;

            var stats = data.InitialColorStats;
            if (stats == null || stats.Count == 0) return false;

            int safeIndex = Mathf.Clamp(colorStatIndex, 0, stats.Count - 1);
            colorStatIndex = safeIndex;
            color = stats[safeIndex].color;
            return true;
        }

        void OnDrawGizmosSelected()
        {
            Transform origin = firePoint != null ? firePoint : transform;
            Vector3 axis = localFireAxis.sqrMagnitude > 0.0001f ? localFireAxis.normalized : Vector3.forward;
            Vector3 direction = origin.TransformDirection(axis);

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(origin.position, 0.03f);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origin.position, origin.position + direction * fireDistance);

            // Draw marker at last erased position
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(lastEraseWorldPosition, 0.1f);
        }
    }
}
