using UnityEngine;
using MCP.SandFramework.Runtime;
using MCP.SandFramework.Runtime.Utilities;

namespace MCP.SandFramework.Editor
{
    public static class SandParticleBuilder
    {
        public static Particle[] Build(ImageCoordinateColorMap map, int targetWidth, int targetHeight, int upscaleMultiplier, byte noiseColorRatio, out int particlesPlaced)
        {
            Particle[] particles = new Particle[targetWidth * targetHeight];
            particlesPlaced = 0;

            if (map == null || map.points == null)
            {
                return particles;
            }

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

                        particlesPlaced++;
                    }
                }
            }

            return particles;
        }
    }
}


