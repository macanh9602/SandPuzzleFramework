using System.Collections.Generic;
using UnityEngine;
using SandJob.Editor.Data;

namespace SandJob.Editor.Controllers
{
    public static class SandBakeBatchProcessor
    {
        public static void BatchBake(List<Texture2D> textures, SandBakePresetProfile preset, string outputFolder)
        {
            if (textures == null || textures.Count == 0 || preset == null)
            {
                return;
            }

            SandBakeImportHelper importHelper = new SandBakeImportHelper();

            foreach (var tex in textures)
            {
                if (tex == null) continue;

                // Temporary fix for texture readable status if not persistently fixed
                bool didTemporaryFix = false;
                if (importHelper.Attach(tex) && !tex.isReadable)
                {
                    importHelper.ApplyFixes(false); // temporary
                    didTemporaryFix = true;
                }

                try
                {
                    SandBakePipeline.BakeContext ctx = new SandBakePipeline.BakeContext
                    {
                        sourceTexture = tex,
                        preset = preset,
                        outputFolder = outputFolder,
                        outputAssetName = tex.name + "_Baked",
                        focusCreatedAsset = false // Don't focus during batch
                    };

                    SandBakePipeline.Bake(ctx);
                }
                finally
                {
                    if (didTemporaryFix)
                    {
                        importHelper.Rollback();
                    }
                }
            }
        }
    }
}
