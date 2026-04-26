using Unity.Jobs;
using UnityEngine;
using MCP.SandFramework.Runtime;

namespace MCP.SandFramework.Runtime
{
    /// <summary>
    /// Handles rendering of grid to display texture.
    /// Converts colorBuffer to texture and applies to material.
    /// </summary>
    public class SandRenderer
    {
        private SandGrid grid;
        private MeshRenderer displayRenderer;
        private Texture2D displayTexture;
        private bool textureCreated;
        private readonly bool enableNoiseColor;
        private readonly byte defaultNoiseColorRatio;
        private readonly byte noiseColorDarkenPercent;
        private readonly byte noiseColorLightenPercent;

        public SandRenderer(
            MeshRenderer displayRenderer,
            SandGrid grid,
            int width,
            int height,
            bool enableNoiseColor,
            byte defaultNoiseColorRatio,
            byte noiseColorDarkenPercent,
            byte noiseColorLightenPercent)
        {
            this.displayRenderer = displayRenderer;
            this.grid = grid;
            this.textureCreated = false;
            this.enableNoiseColor = enableNoiseColor;
            this.defaultNoiseColorRatio = defaultNoiseColorRatio;
            this.noiseColorDarkenPercent = noiseColorDarkenPercent;
            this.noiseColorLightenPercent = noiseColorLightenPercent;

            InitializeTexture(width, height);
        }

        /// <summary>
        /// Initialize display texture.
        /// </summary>
        private void InitializeTexture(int width, int height)
        {
            if (displayRenderer == null)
                return;

            displayTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            displayTexture.filterMode = FilterMode.Point;
            displayRenderer.sharedMaterial.mainTexture = displayTexture;
            textureCreated = true;
        }

        /// <summary>
        /// Render grid to texture (runs RenderGridJob).
        /// </summary>
        public void RenderGrid(JobHandle dependency)
        {
            if (!textureCreated || grid == null || !grid.IsCreated)
                return;

            var renderJob = new RenderGridJob
            {
                grid = grid.ParticleGrid,
                colorBuffer = grid.ColorBuffer,
                enableNoiseColor = enableNoiseColor,
                defaultNoiseColorRatio = defaultNoiseColorRatio,
                noiseColorDarkenPercent = noiseColorDarkenPercent,
                noiseColorLightenPercent = noiseColorLightenPercent
            };

            JobHandle renderHandle = renderJob.Schedule(grid.ParticleGrid.Length, 64, dependency);
            renderHandle.Complete();

            // Update texture with color buffer
            displayTexture.SetPixelData(grid.ColorBuffer, 0);
            displayTexture.Apply();
        }

        /// <summary>
        /// Cleanup texture on dispose.
        /// </summary>
        public void Dispose()
        {
            if (displayTexture != null)
            {
                if (!Application.isPlaying)
                {
                    Object.DestroyImmediate(displayTexture);
                    return;
                }
                Object.Destroy(displayTexture);
            }
        }
    }
}


