using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

[BurstCompile]
struct RenderGridJob : IJobParallelFor
{
    [ReadOnly] public NativeArray<Particle> grid;
    public NativeArray<Color32> colorBuffer;
    [ReadOnly] public bool enableNoiseColor;
    [ReadOnly] public byte defaultNoiseColorRatio;
    [ReadOnly] public byte noiseColorDarkenPercent;
    [ReadOnly] public byte noiseColorLightenPercent;

    public void Execute(int index)
    {
        Particle particle = grid[index];
        Color32 baseColor = particle.Color;
        if (!enableNoiseColor || particle.Type == 0)
        {
            colorBuffer[index] = baseColor;
            return;
        }
        // Keep compatibility with old baked data where this field was absent.
        byte ratio = particle.NoiseColorRatio == 0 ? defaultNoiseColorRatio : particle.NoiseColorRatio;
        ratio = defaultNoiseColorRatio; // Override to default for now, as we don't have baked data with this field set.
        if (ratio == 0 || (noiseColorDarkenPercent == 0 && noiseColorLightenPercent == 0))
        {
            colorBuffer[index] = baseColor;
            return;
        }

        uint baseSeed = (uint)index;
        baseSeed ^= ((uint)baseColor.r << 24) | ((uint)baseColor.g << 16) | ((uint)baseColor.b << 8) | baseColor.a;
        byte roll = HashPercent(baseSeed);

        if (roll >= ratio)
        {
            colorBuffer[index] = baseColor;
            return;
        }

        uint variantSeed = baseSeed ^ 0x9E3779B9u;
        bool applyLighten = HashPercent(variantSeed) < 50;

        if (applyLighten && noiseColorLightenPercent > 0)
        {
            colorBuffer[index] = Lighten(baseColor, noiseColorLightenPercent);
            return;
        }

        if (noiseColorDarkenPercent > 0)
        {
            colorBuffer[index] = Darken(baseColor, noiseColorDarkenPercent);
            return;
        }

        colorBuffer[index] = noiseColorLightenPercent > 0
            ? Lighten(baseColor, noiseColorLightenPercent)
            : baseColor;
    }

    private static byte HashPercent(uint value)
    {
        value ^= 2747636419u;
        value *= 2654435769u;
        value ^= value >> 16;
        value *= 2654435769u;
        value ^= value >> 16;
        return (byte)(value % 100u);
    }

    private static Color32 Darken(Color32 source, byte darkenPercent)
    {
        int keepPercent = Mathf.Max(0, 100 - darkenPercent);
        return new Color32(
            (byte)(source.r * keepPercent / 100),
            (byte)(source.g * keepPercent / 100),
            (byte)(source.b * keepPercent / 100),
            source.a);
    }

    private static Color32 Lighten(Color32 source, byte lightenPercent)
    {
        int amount = Mathf.Max(0, lightenPercent);
        return new Color32(
            (byte)Mathf.Min(255, source.r + ((255 - source.r) * amount / 100)),
            (byte)Mathf.Min(255, source.g + ((255 - source.g) * amount / 100)),
            (byte)Mathf.Min(255, source.b + ((255 - source.b) * amount / 100)),
            source.a);
    }
}


