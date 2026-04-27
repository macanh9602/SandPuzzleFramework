using UnityEngine;
using MCP.SandFramework.Runtime.Core;
using System.Collections;

namespace MCP.SandFramework.Samples
{
    public class AutoShowcase : MonoBehaviour
    {
        public SandSimulationController sandSimulation;
        
        [Header("Showcase Sequence")]
        public float initialDelay = 1f;
        public float eraseRadius = 2f;
        public int steps = 50;
        public float stepDelay = 0.05f;

        private void Start()
        {
            if (sandSimulation == null) sandSimulation = Object.FindFirstObjectByType<SandSimulationController>();
            
            if (sandSimulation != null)
            {
                StartCoroutine(ShowcaseRoutine());
            }
        }

        private IEnumerator ShowcaseRoutine()
        {
            yield return new WaitForSeconds(initialDelay);

            // A simple circular erase pattern
            Vector3 center = sandSimulation.transform.position;
            
            for (int i = 0; i < steps; i++)
            {
                float angle = i * 0.5f;
                float radius = eraseRadius * (i / (float)steps);
                
                Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
                Vector3 rayOrigin = center + offset + Vector3.back * 10f;
                
                Ray ray = new Ray(rayOrigin, Vector3.forward);
                
                // Keep the brush size large for the showcase
                sandSimulation.Settings.eraseBrushRadius = 5;
                sandSimulation.TryEraseFromWorldRay(ray, 100f, true);
                
                yield return new WaitForSeconds(stepDelay);
            }
            
            // Big clear at the end
            yield return new WaitForSeconds(1f);
            
            Ray bigRay = new Ray(center + Vector3.back * 10f, Vector3.forward);
            sandSimulation.Settings.eraseBrushRadius = 20;
            sandSimulation.TryEraseFromWorldRay(bigRay, 100f, false);
        }
    }
}
