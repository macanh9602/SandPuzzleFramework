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
        public int colorStatIndex = 0;

        [Header("Debug")]
        [SerializeField] private bool drawDebugRay = true;
        [SerializeField] private Color debugRayColor = Color.red;
        [SerializeField] private Vector2 lastEraseRelativePosition;
        [SerializeField] private Vector3 lastEraseWorldPosition;
        [Header("Eat Options")]
        [SerializeField, Min(1)] private int eatFxClusterCount = 3;
        [SerializeField, Min(0.01f)] private float minClusterDistance = 0.2f;
        private float timeDelayEating = 0f;
        float targetStep = 0.02f;

        public SandSimulationController SandSimulation => sandSimulation;

        void Reset()
        {

        }

        void Start()
        {
            Reset();
        }

        void Update()
        {
            if (sandSimulation == null)
            {
                return;
            }

            Transform origin = firePoint != null ? firePoint : transform;
            Vector3 axis = localFireAxis.sqrMagnitude > 0.0001f ? localFireAxis.normalized : Vector3.forward;
            Vector3 direction = origin.TransformDirection(axis);

            Ray fireRay = new Ray(origin.position, direction);
            if (drawDebugRay)
            {
                Debug.DrawRay(fireRay.origin, fireRay.direction * fireDistance, debugRayColor, 0f);
            }
            timeDelayEating += Time.deltaTime;
            if (timeDelayEating >= targetStep)
            {
                if (eraseByColor && TryGetTargetColor(out Color32 targetColor))
                {
                    int biteSize = 20;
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
                }
                timeDelayEating = 0;
            }

        }

        private bool TryGetTargetColor(out Color32 color)
        {
            color = default;

            SandDataAsset data = sandSimulation != null ? sandSimulation.SandData : null;
            if (data == null)
                return false;
            var stats = data.InitialColorStats;
            if (stats == null || stats.Count == 0)
                return false;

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
        }

    }
}


