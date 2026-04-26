using UnityEngine;
using MCP.SandFramework.Editor;
using System;

namespace MCP.SandFramework.Editor
{
    public class SandBakePreviewController : IDisposable
    {
        private SandBakeStatsViewModel viewModel;

        public SandBakePreviewController(SandBakeStatsViewModel vm)
        {
            this.viewModel = vm;
        }

        public void UpdatePreview(Texture2D source, SandBakePresetProfile preset)
        {
            if (viewModel.PreviewTexture != null)
            {
                UnityEngine.Object.DestroyImmediate(viewModel.PreviewTexture);
                viewModel.PreviewTexture = null;
            }

            SandBakePreviewAnalyzer.Analyze(source, preset, viewModel);

            if (source != null && preset != null && source.isReadable)
            {
                viewModel.PreviewTexture = SandBakePreviewTextureGenerator.GenerateFilteredPreview(source, preset);
            }
        }

        public void Dispose()
        {
            if (viewModel != null && viewModel.PreviewTexture != null)
            {
                UnityEngine.Object.DestroyImmediate(viewModel.PreviewTexture);
                viewModel.PreviewTexture = null;
            }
        }
    }
}


