using System.Collections.Generic;
using Reusable.ImageCoordinateColor;
using SandJob.Data;
using UnityEditor;
using UnityEngine;

namespace SandJob.Editor
{
    [System.Obsolete("Use SandBakeEditorWindow (UI Toolkit) instead. This class will be removed in future versions.")]
    public class SandDataBakerWindow : EditorWindow
    {
        [SerializeField] private Texture2D sourceTexture;
        [SerializeField, Min(1)] private int upscaleMultiplier = 1;
        [SerializeField, Range(1, 64)] private byte colorStatsTolerance = 16;
        [SerializeField, Range(0, 100)] private byte particleNoiseColorRatio = 28;
        [SerializeField] private ImageCoordinateColorSettings converterSettings = new ImageCoordinateColorSettings();
        [SerializeField] private UnityEditor.Presets.Preset texturePreset;
        [SerializeField] private string path = "Assets/_Core/Scripts/SandJob/SO";
        [SerializeField] private string outputAssetName = "SandData_Baked";

        [MenuItem("Tools/SandJob/Bake Sand Data Asset")]
        public static void Open()
        {
            GetWindow<SandDataBakerWindow>("Sand Data Baker");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Bake Texture2D to SandDataAsset", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            sourceTexture = (Texture2D)EditorGUILayout.ObjectField("Source Texture", sourceTexture, typeof(Texture2D), false);
            upscaleMultiplier = EditorGUILayout.IntSlider("Upscale Multiplier", upscaleMultiplier, 1, 8);
            colorStatsTolerance = (byte)EditorGUILayout.IntSlider("Color Stats Tolerance", colorStatsTolerance, 1, 64);
            particleNoiseColorRatio = (byte)EditorGUILayout.IntSlider("Particle Noise Color Ratio", particleNoiseColorRatio, 0, 100);

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Image Filter Settings", EditorStyles.boldLabel);
            converterSettings.ignoreTransparent = EditorGUILayout.Toggle("Ignore Transparent", converterSettings.ignoreTransparent);
            converterSettings.alphaThreshold = EditorGUILayout.Slider("Alpha Threshold", converterSettings.alphaThreshold, 0f, 1f);
            if (!converterSettings.ignoreTransparent)
            {
                converterSettings.forceTransparentToColor = EditorGUILayout.Toggle("Force Transparent To Color", converterSettings.forceTransparentToColor);
                if (converterSettings.forceTransparentToColor)
                {
                    converterSettings.transparentReplacementColor = EditorGUILayout.ColorField("Transparent Replacement", converterSettings.transparentReplacementColor);
                }
            }
            converterSettings.flipY = EditorGUILayout.Toggle("Flip Y", converterSettings.flipY);
            converterSettings.ignoreExactColor = EditorGUILayout.Toggle("Ignore Exact Color", converterSettings.ignoreExactColor);
            converterSettings.ignoredColor = EditorGUILayout.ColorField("Ignored Color", converterSettings.ignoredColor);
            converterSettings.ignoredColorTolerance = EditorGUILayout.Slider("Ignored Color Tolerance", converterSettings.ignoredColorTolerance, 0f, 1f);
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Automation Settings", EditorStyles.boldLabel);
            texturePreset = (UnityEditor.Presets.Preset)EditorGUILayout.ObjectField(new GUIContent("Texture Preset", "Apply to source texture temporarily before baking"), texturePreset, typeof(UnityEditor.Presets.Preset), false);
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Output Settings", EditorStyles.boldLabel);
            path = EditorGUILayout.TextField("Output Path", path);
            outputAssetName = EditorGUILayout.TextField("Output Asset Name", outputAssetName);

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(sourceTexture == null))
            {
                if (GUILayout.Button("Bake SandDataAsset", GUILayout.Height(28)))
                {
                    Bake();
                }
            }
        }

        private void Bake()
        {
            string folder = string.IsNullOrWhiteSpace(path) ? GetSelectedFolderOrDefault() : path;
            string safeName = string.IsNullOrWhiteSpace(outputAssetName) ? "SandData_Baked" : outputAssetName.Trim();

            BakeSandDataAsset(sourceTexture, folder, safeName, upscaleMultiplier, colorStatsTolerance, particleNoiseColorRatio, converterSettings, true, texturePreset);
        }

        public static SandDataAsset BakeSandDataAsset(
            Texture2D sourceTexture,
            string outputFolder,
            string outputAssetName,
            int upscaleMultiplier,
            byte colorStatsTolerance,
            byte particleNoiseColorRatio,
            ImageCoordinateColorSettings converterSettings,
            bool focusCreatedAsset,
            UnityEditor.Presets.Preset importerPreset = null)
        {
            if (sourceTexture == null)
            {
                EditorUtility.DisplayDialog("Missing Texture", "Please assign a source texture.", "OK");
                return null;
            }

            string assetPath = AssetDatabase.GetAssetPath(sourceTexture);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            
            bool presetApplied = false;
            UnityEditor.Presets.Preset originalPreset = null;

            if (importer != null && importerPreset != null && importerPreset.CanBeAppliedTo(importer))
            {
                originalPreset = new UnityEditor.Presets.Preset(importer);
                if (importerPreset.ApplyTo(importer))
                {
                    importer.SaveAndReimport();
                    presetApplied = true;
                    sourceTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                }
            }

            try
            {
                if (!sourceTexture.isReadable)
                {
                    EditorUtility.DisplayDialog("Texture Not Readable", "Enable Read/Write in the texture import settings before baking.", "OK");
                    return null;
                }

                int safeUpscale = Mathf.Clamp(upscaleMultiplier, 1, 8);
            byte safeTolerance = (byte)Mathf.Clamp(colorStatsTolerance, 1, 64);
            byte safeNoiseRatio = (byte)Mathf.Clamp(particleNoiseColorRatio, 0, 100);
            ImageCoordinateColorSettings settings = converterSettings ?? new ImageCoordinateColorSettings();

            int width = sourceTexture.width * safeUpscale;
            int height = sourceTexture.height * safeUpscale;
            Particle[] particles = new Particle[width * height];

            ImageCoordinateColorMap map = ImageCoordinateColorConverter.Convert(sourceTexture, settings);
            if (map == null)
            {
                EditorUtility.DisplayDialog("Bake Failed", "Could not convert texture to coordinate-color map.", "OK");
                return null;
            }

            int particlesPlaced = FillParticles(map, width, height, particles, safeUpscale, safeNoiseRatio);
            List<ColorStat> stats = BuildColorStats(particles, safeTolerance, particlesPlaced);

            string folder = string.IsNullOrWhiteSpace(outputFolder) ? GetSelectedFolderOrDefault() : outputFolder;
            string safeName = string.IsNullOrWhiteSpace(outputAssetName) ? "SandData_Baked" : outputAssetName.Trim();
            string desiredPath = $"{folder}/{safeName}.asset";
            string fullPath = ResolveOutputPath(desiredPath);
            if (string.IsNullOrEmpty(fullPath))
            {
                return null;
            }

            SandDataAsset dataAsset = CreateInstance<SandDataAsset>();
            dataAsset.SetData(width, height, particles, stats, particlesPlaced, safeUpscale);

            AssetDatabase.CreateAsset(dataAsset, fullPath);
            EditorUtility.SetDirty(dataAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (focusCreatedAsset)
            {
                Selection.activeObject = dataAsset;
                EditorGUIUtility.PingObject(dataAsset);
            }

            Debug.Log($"[SandDataBaker] Created {fullPath} | Grid: {width}x{height} | Particles: {particlesPlaced}");
            return dataAsset;
            }
            finally
            {
                if (presetApplied && originalPreset != null && importer != null)
                {
                    originalPreset.ApplyTo(importer);
                    importer.SaveAndReimport();
                }
            }
        }

        private static string ResolveOutputPath(string desiredPath)
        {
            if (!AssetDatabase.LoadMainAssetAtPath(desiredPath))
            {
                return desiredPath;
            }

            int choice = EditorUtility.DisplayDialogComplex(
                "SandDataAsset already exists",
                $"Asset already exists at:\n{desiredPath}\n\nChoose what you want to do:",
                "Replace",
                "Cancel",
                "Create New");

            if (choice == 0)
            {
                AssetDatabase.DeleteAsset(desiredPath);
                return desiredPath;
            }

            if (choice == 2)
            {
                return AssetDatabase.GenerateUniqueAssetPath(desiredPath);
            }

            return string.Empty;
        }

        private static int FillParticles(ImageCoordinateColorMap map, int targetWidth, int targetHeight, Particle[] particles, int upscaleMultiplier, byte noiseColorRatio)
        {
            int placed = 0;

            for (int i = 0; i < map.points.Count; i++)
            {
                ImageCoordinateColorPoint point = map.points[i];
                int baseX = point.coordinate.x;
                int baseY = point.coordinate.y;
                Color32 pixel = (Color32)point.color;

                for (int dz = 0; dz < upscaleMultiplier; dz++)
                {
                    for (int dx = 0; dx < upscaleMultiplier; dx++)
                    {
                        int tx = baseX * upscaleMultiplier + dx;
                        int ty = baseY * upscaleMultiplier + dz;

                        if (tx < 0 || tx >= targetWidth || ty < 0 || ty >= targetHeight)
                        {
                            continue;
                        }

                        int index = ty * targetWidth + tx;
                        particles[index] = new Particle
                        {
                            Type = 1,
                            Color = pixel,
                            NoiseColorRatio = noiseColorRatio,
                            IsUpdated = false
                        };

                        placed++;
                    }
                }
            }

            return placed;
        }

        private static List<ColorStat> BuildColorStats(Particle[] particles, byte tolerance, int totalParticles)
        {
            List<ColorStat> stats = new List<ColorStat>();
            if (particles == null || totalParticles <= 0)
            {
                return stats;
            }

            Dictionary<uint, int> counts = new Dictionary<uint, int>();

            for (int i = 0; i < particles.Length; i++)
            {
                if (particles[i].Type == 0)
                {
                    continue;
                }

                Color32 quantized = ApplyTolerance(particles[i].Color, tolerance);
                uint key = ColorToUint(quantized);

                if (counts.TryGetValue(key, out int current))
                {
                    counts[key] = current + 1;
                }
                else
                {
                    counts.Add(key, 1);
                }
            }

            foreach (KeyValuePair<uint, int> kv in counts)
            {
                stats.Add(new ColorStat
                {
                    color = UintToColor(kv.Key),
                    count = kv.Value,
                    percentage = (float)kv.Value / totalParticles * 100f
                });
            }

            stats.Sort((a, b) => b.count.CompareTo(a.count));
            return stats;
        }

        private static Color32 ApplyTolerance(Color32 color, byte tolerance)
        {
            if (tolerance <= 1)
            {
                return color;
            }

            return new Color32(
                QuantizeChannel(color.r, tolerance),
                QuantizeChannel(color.g, tolerance),
                QuantizeChannel(color.b, tolerance),
                color.a);
        }

        private static byte QuantizeChannel(byte value, byte step)
        {
            int half = step / 2;
            int quantized = ((value + half) / step) * step;
            if (quantized > 255)
            {
                quantized = 255;
            }

            return (byte)quantized;
        }

        private static uint ColorToUint(Color32 color)
        {
            return ((uint)color.r << 24)
                   | ((uint)color.g << 16)
                   | ((uint)color.b << 8)
                   | color.a;
        }

        private static Color32 UintToColor(uint packed)
        {
            byte r = (byte)((packed >> 24) & 0xFF);
            byte g = (byte)((packed >> 16) & 0xFF);
            byte b = (byte)((packed >> 8) & 0xFF);
            byte a = (byte)(packed & 0xFF);
            return new Color32(r, g, b, a);
        }

        private static string GetSelectedFolderOrDefault()
        {
            Object selected = Selection.activeObject;
            if (selected != null)
            {
                string path = AssetDatabase.GetAssetPath(selected);
                if (!string.IsNullOrEmpty(path))
                {
                    if (AssetDatabase.IsValidFolder(path))
                    {
                        return path;
                    }

                    string folder = System.IO.Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(folder) && AssetDatabase.IsValidFolder(folder))
                    {
                        return folder.Replace('\\', '/');
                    }
                }
            }

            return "Assets";
        }
    }
}
