using System;
using UnityEngine;

namespace MCP.SandFramework.Runtime.Utilities
{
    [Serializable]
    public class ImageCoordinateColorSettings
    {
        public bool ignoreTransparent = false;
        [Range(0f, 1f)]
        public float alphaThreshold = 0.1f;
        public bool forceTransparentToColor = false;
        public Color transparentReplacementColor = new Color(0f, 0f, 0f, 0f);
        public bool flipY = false;
        public bool ignoreExactColor = false;
        public Color ignoredColor = Color.clear;
        [Range(0f, 1f)]
        public float ignoredColorTolerance = 0.01f;
    }
}


