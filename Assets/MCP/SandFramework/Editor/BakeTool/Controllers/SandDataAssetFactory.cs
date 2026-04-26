using UnityEngine;
using UnityEditor;
using MCP.SandFramework.Runtime;
using System.Collections.Generic;

namespace MCP.SandFramework.Editor
{
    public static class SandDataAssetFactory
    {
        public static SandDataAsset CreateAsset(
            string fullPath, 
            int width, 
            int height, 
            Particle[] particles, 
            List<ColorStat> stats, 
            int particlesPlaced, 
            int upscaleMultiplier,
            Texture2D sourceTexture,
            string presetName)
        {
            if (string.IsNullOrEmpty(fullPath))
            {
                return null;
            }

            SandDataAsset dataAsset = ScriptableObject.CreateInstance<SandDataAsset>();
            dataAsset.SetData(width, height, particles, stats, particlesPlaced, upscaleMultiplier);
            
            // Set metadata
            dataAsset.SetMetadata(sourceTexture, presetName, System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), "1.0");

            AssetDatabase.CreateAsset(dataAsset, fullPath);
            EditorUtility.SetDirty(dataAsset);
            AssetDatabase.SaveAssets();

            return dataAsset;
        }
    }
}


