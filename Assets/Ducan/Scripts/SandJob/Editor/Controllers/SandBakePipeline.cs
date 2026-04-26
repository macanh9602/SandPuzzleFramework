using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using SandJob.Data;
using Reusable.ImageCoordinateColor;
using SandJob.Editor.Data;

namespace SandJob.Editor.Controllers
{
    public static class SandBakePipeline
    {
        public class BakeContext
        {
            public Texture2D sourceTexture;
            public string outputFolder;
            public string outputAssetName;
            public SandBakePresetProfile preset;
            public bool focusCreatedAsset;
        }

        public class BakeResult
        {
            public bool Success;
            public string ErrorMessage;
            public SandDataAsset Asset;
        }

        public static BakeResult Bake(BakeContext context)
        {
            if (context.sourceTexture == null)
            {
                return new BakeResult { Success = false, ErrorMessage = "Missing source texture." };
            }

            if (context.preset == null)
            {
                return new BakeResult { Success = false, ErrorMessage = "Missing bake preset." };
            }

            if (!context.sourceTexture.isReadable)
            {
                return new BakeResult { Success = false, ErrorMessage = "Texture is not readable. Run Import Helper first." };
            }

            int safeUpscale = Mathf.Clamp(context.preset.upscaleMultiplier, 1, 8);
            byte safeTolerance = (byte)Mathf.Clamp(context.preset.colorStatsTolerance, 1, 64);
            byte safeNoiseRatio = (byte)Mathf.Clamp(context.preset.particleNoiseColorRatio, 0, 100);

            // 1. Convert
            ImageCoordinateColorMap map = ImageCoordinateColorConverter.Convert(context.sourceTexture, context.preset.converterSettings);
            if (map == null)
            {
                return new BakeResult { Success = false, ErrorMessage = "Could not convert texture to coordinate-color map." };
            }

            int targetWidth = context.sourceTexture.width * safeUpscale;
            int targetHeight = context.sourceTexture.height * safeUpscale;

            // 2. Build Particles
            int particlesPlaced = 0;
            Particle[] particles = SandParticleBuilder.Build(map, targetWidth, targetHeight, safeUpscale, safeNoiseRatio, out particlesPlaced);

            // 3. Build Color Stats
            List<ColorStat> stats = SandColorStatsBuilder.Build(particles, safeTolerance, particlesPlaced);

            // 4. Resolve Output Path
            string safeName = string.IsNullOrWhiteSpace(context.outputAssetName) ? "SandData_Baked" : context.outputAssetName.Trim();
            string folder = string.IsNullOrWhiteSpace(context.outputFolder) ? "Assets" : context.outputFolder;
            string desiredPath = $"{folder}/{safeName}.asset";
            
            string fullPath = SandBakePathSelector.ResolveOutputPath(desiredPath);
            if (string.IsNullOrEmpty(fullPath))
            {
                return new BakeResult { Success = false, ErrorMessage = "Output path resolving cancelled." };
            }

            // 5. Create Asset
            SandDataAsset dataAsset = SandDataAssetFactory.CreateAsset(
                fullPath,
                targetWidth,
                targetHeight,
                particles,
                stats,
                particlesPlaced,
                safeUpscale,
                context.sourceTexture,
                context.preset.name
            );

            if (dataAsset == null)
            {
                return new BakeResult { Success = false, ErrorMessage = "Failed to create SandDataAsset." };
            }

            if (context.focusCreatedAsset)
            {
                Selection.activeObject = dataAsset;
                EditorGUIUtility.PingObject(dataAsset);
            }

            Debug.Log($"[SandBakePipeline] Created {fullPath} | Grid: {targetWidth}x{targetHeight} | Particles: {particlesPlaced}");
            return new BakeResult { Success = true, Asset = dataAsset };
        }
    }
}
