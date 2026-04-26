using System.Collections.Generic;
using SandJob.Editor.Controllers;
using SandJob.Data;
using UnityEngine;

namespace SandJob.Editor.Data
{
    public class SandBakeStatsViewModel
    {
        public int TotalParticles { get; set; }
        public int DimensionsWidth { get; set; }
        public int DimensionsHeight { get; set; }
        public int MemoryEstimatedKB { get; set; }
        public List<ColorStat> ColorStats { get; set; } = new List<ColorStat>();
        public List<SandBakeValidator.ValidationWarning> Warnings { get; set; } = new List<SandBakeValidator.ValidationWarning>();
        public Texture2D SourceTexture { get; set; }
        public Texture2D PreviewTexture { get; set; }
        public bool IsDirty { get; set; }
    }
}
