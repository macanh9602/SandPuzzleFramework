using MCP.SandFramework.Runtime;
using UnityEngine;

namespace MCP.SandFramework.Samples
{
    [CreateAssetMenu(fileName = "BucketPreset", menuName = "SandJob/Demo/Bucket Preset")]
    public class BucketPresetProfile : ScriptableObject
    {
        public string presetName = "New Preset";
        
        [Header("Bucket Settings")]
        public bool eraseByColor = true;
        public int biteSize = 20;
        public float eatSpeed = 0.02f;
        public float fireDistance = 50f;
        
        [Header("Simulation Settings Override")]
        public bool useDelayedErasing = true;
        public int brushRadius = 2;
        public int particlesPerFrame = 200;

        public void ApplyTo(Bucket bucket)
        {
            if (bucket == null) return;
            bucket.SetEraseByColor(eraseByColor);
            bucket.SetBiteSize(biteSize);
            bucket.SetEatSpeed(eatSpeed);
            bucket.SetFireDistance(fireDistance);

            if (bucket.SandSimulation != null && bucket.SandSimulation.Settings != null)
            {
                bucket.SandSimulation.Settings.useDelayedErasing = useDelayedErasing;
                bucket.SandSimulation.Settings.eraseBrushRadius = brushRadius;
                bucket.SandSimulation.Settings.particlesPerFrame = particlesPerFrame;
            }
        }
    }
}

