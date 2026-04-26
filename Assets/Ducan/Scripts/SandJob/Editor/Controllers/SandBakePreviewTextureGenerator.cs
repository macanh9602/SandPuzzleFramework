using UnityEngine;
using Reusable.ImageCoordinateColor;
using SandJob.Editor.Data;

namespace SandJob.Editor.Controllers
{
    public static class SandBakePreviewTextureGenerator
    {
        public static Texture2D GenerateFilteredPreview(Texture2D source, SandBakePresetProfile preset)
        {
            if (source == null || preset == null) return null;

            if (!source.isReadable)
            {
                return null;
            }

            ImageCoordinateColorMap map = ImageCoordinateColorConverter.Convert(source, preset.converterSettings);
            if (map == null) return null;

            int w = source.width;
            int h = source.height;

            Texture2D preview = new Texture2D(w, h, TextureFormat.RGBA32, false);
            preview.filterMode = FilterMode.Point; // Keep it sharp for UI

            Color32 clearColor = new Color32(0, 0, 0, 0);
            Color32[] pixels = new Color32[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clearColor;

            foreach (var pt in map.points)
            {
                int x = pt.coordinate.x;
                int y = pt.coordinate.y;
                
                // If flipY is applied in Converter, coordinate is already flipped.
                if (x >= 0 && x < w && y >= 0 && y < h)
                {
                    pixels[y * w + x] = pt.color;
                }
            }

            preview.SetPixels32(pixels);
            preview.Apply();

            return preview;
        }
    }
}
