using UnityEditor;
using UnityEngine;

namespace MCP.SandFramework.Editor
{
    public class SandBakeImportHelper
    {
        private TextureImporter importer;
        private UnityEditor.Presets.Preset originalPreset;
        private bool isModified = false;

        public bool Attach(Texture2D texture)
        {
            if (texture == null) return false;
            string assetPath = AssetDatabase.GetAssetPath(texture);
            importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            
            if (importer != null)
            {
                originalPreset = new UnityEditor.Presets.Preset(importer);
                return true;
            }
            return false;
        }

        public void ApplyFixes(bool persistent = false)
        {
            if (importer == null) return;

            bool changed = false;

            if (!importer.isReadable)
            {
                importer.isReadable = true;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
                isModified = true;

                if (persistent)
                {
                    // If persistent, we consider the new state as original to prevent rollback
                    originalPreset = new UnityEditor.Presets.Preset(importer);
                    isModified = false; 
                }
            }
        }

        public void Rollback()
        {
            if (isModified && importer != null && originalPreset != null)
            {
                originalPreset.ApplyTo(importer);
                importer.SaveAndReimport();
                isModified = false;
            }
        }
    }
}


