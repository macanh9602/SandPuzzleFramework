using System.Collections.Generic;
using UnityEngine;
using MCP.SandFramework.Editor;
using MCP.SandFramework.Runtime;
using MCP.SandFramework.Runtime.Utilities;

namespace MCP.SandFramework.Editor
{
    public static class SandBakePreviewAnalyzer
    {
        public static void Analyze(Texture2D source, SandBakePresetProfile preset, SandBakeStatsViewModel viewModel)
        {
            if (source == null || preset == null)
            {
                ClearViewModel(viewModel);
                return;
            }

            viewModel.Warnings = SandBakeValidator.ValidateTexture(source);
            viewModel.SourceTexture = source;

            if (!source.isReadable)
            {
                // Can't analyze pixels if not readable
                viewModel.TotalParticles = 0;
                viewModel.ColorStats.Clear();
                return;
            }

            ImageCoordinateColorMap map = ImageCoordinateColorConverter.Convert(source, preset.converterSettings);
            if (map == null) return;

            int targetWidth = source.width * preset.upscaleMultiplier;
            int targetHeight = source.height * preset.upscaleMultiplier;

            viewModel.DimensionsWidth = targetWidth;
            viewModel.DimensionsHeight = targetHeight;

            int placed = map.points.Count * preset.upscaleMultiplier * preset.upscaleMultiplier;
            viewModel.TotalParticles = placed;

            // Memory estimation
            long memBytes = (long)targetWidth * targetHeight * 12;
            viewModel.MemoryEstimatedKB = (int)(memBytes / 1024);

            Dictionary<uint, int> counts = new Dictionary<uint, int>();
            foreach (var pt in map.points)
            {
                Color32 color = ApplyTolerance(pt.color, preset.colorStatsTolerance);
                uint key = ColorToUint(color);
                int countMultiplier = preset.upscaleMultiplier * preset.upscaleMultiplier;

                if (counts.TryGetValue(key, out int current))
                {
                    counts[key] = current + countMultiplier;
                }
                else
                {
                    counts.Add(key, countMultiplier);
                }
            }

            List<ColorStat> stats = new List<ColorStat>();
            foreach (KeyValuePair<uint, int> kv in counts)
            {
                stats.Add(new ColorStat
                {
                    color = UintToColor(kv.Key),
                    count = kv.Value,
                    percentage = (float)kv.Value / placed * 100f
                });
            }

            stats.Sort((a, b) => b.count.CompareTo(a.count));
            viewModel.ColorStats = stats;
        }

        private static Color32 ApplyTolerance(Color32 color, byte tolerance)
        {
            if (tolerance <= 1) return color;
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
            if (quantized > 255) quantized = 255;
            return (byte)quantized;
        }

        private static uint ColorToUint(Color32 color)
        {
            return ((uint)color.r << 24) | ((uint)color.g << 16) | ((uint)color.b << 8) | color.a;
        }

        private static Color32 UintToColor(uint packed)
        {
            byte r = (byte)((packed >> 24) & 0xFF);
            byte g = (byte)((packed >> 16) & 0xFF);
            byte b = (byte)((packed >> 8) & 0xFF);
            byte a = (byte)(packed & 0xFF);
            return new Color32(r, g, b, a);
        }

        private static void ClearViewModel(SandBakeStatsViewModel vm)
        {
            vm.TotalParticles = 0;
            vm.ColorStats.Clear();
            vm.Warnings.Clear();
            vm.DimensionsWidth = 0;
            vm.DimensionsHeight = 0;
            vm.MemoryEstimatedKB = 0;
            vm.SourceTexture = null;
        }
    }
}


