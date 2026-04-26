using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MCP.SandFramework.Editor
{
    public static class SandBakeValidator
    {
        public class ValidationWarning
        {
            public string Message;
            public MessageType Type;
            public bool IsFixable;
        }

        public static List<ValidationWarning> ValidateTexture(Texture2D texture)
        {
            List<ValidationWarning> warnings = new List<ValidationWarning>();
            if (texture == null)
            {
                warnings.Add(new ValidationWarning { Message = "No texture assigned.", Type = MessageType.Error, IsFixable = false });
                return warnings;
            }

            string assetPath = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;

            if (importer == null)
            {
                warnings.Add(new ValidationWarning { Message = "Could not load TextureImporter.", Type = MessageType.Error, IsFixable = false });
                return warnings;
            }

            if (!importer.isReadable)
            {
                warnings.Add(new ValidationWarning { Message = "Read/Write is disabled.", Type = MessageType.Warning, IsFixable = true });
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                warnings.Add(new ValidationWarning { Message = "Compression should be None.", Type = MessageType.Warning, IsFixable = true });
            }

            if (importer.mipmapEnabled)
            {
                warnings.Add(new ValidationWarning { Message = "Generate Mipmaps should be disabled.", Type = MessageType.Warning, IsFixable = true });
            }

            if (importer.filterMode != FilterMode.Point)
            {
                warnings.Add(new ValidationWarning { Message = "Filter Mode should be Point (no filter).", Type = MessageType.Warning, IsFixable = true });
            }

            if (importer.sRGBTexture)
            {
                warnings.Add(new ValidationWarning { Message = "sRGB (Color Texture) should be disabled.", Type = MessageType.Warning, IsFixable = true });
            }

            return warnings;
        }
    }
}


