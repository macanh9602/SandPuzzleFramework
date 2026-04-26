using System.Collections.Generic;
using UnityEngine;
using MCP.SandFramework.Runtime;

namespace MCP.SandFramework.Editor
{
    public static class SandColorStatsBuilder
    {
        public static List<ColorStat> Build(Particle[] particles, byte tolerance, int totalParticles)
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
    }
}


