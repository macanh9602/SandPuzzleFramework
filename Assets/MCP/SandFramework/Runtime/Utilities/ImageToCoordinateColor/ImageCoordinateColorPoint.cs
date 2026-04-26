using System;
using UnityEngine;

namespace MCP.SandFramework.Runtime.Utilities
{
    [Serializable]
    public class ImageCoordinateColorPoint
    {
        public Vector2Int coordinate;
        public Color color;

        public ImageCoordinateColorPoint(Vector2Int coordinate, Color color)
        {
            this.coordinate = coordinate;
            this.color = color;
        }
    }
}


