using UnityEngine;
using MCP.SandFramework.Runtime.Data;

namespace MCP.SandFramework.Runtime.Core
{
    public static class SandSimulationValidator
    {
        public static bool Validate(SandSimulationController controller, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (controller == null)
            {
                errorMessage = "Controller is null.";
                return false;
            }

            if (controller.SandData == null)
            {
                errorMessage = "Missing SandDataAsset. Please assign a baked SandDataAsset.";
                return false;
            }

            if (controller.Settings == null)
            {
                errorMessage = "Missing SimulationSettings. Please assign a Settings profile.";
                return false;
            }

            if (controller.DisplayRenderer == null)
            {
                errorMessage = "Missing Display Renderer (MeshRenderer).";
                return false;
            }

            MeshFilter mf = controller.DisplayRenderer.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                errorMessage = "Display Renderer must have a valid MeshFilter with a Mesh.";
                return false;
            }

            if (!mf.sharedMesh.isReadable)
            {
                errorMessage = "Display Mesh is not Readable. Please check 'Read/Write Enabled' in the model import settings.";
                return false;
            }

            if (!mf.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
            {
                errorMessage = "Display Mesh has no UVs. Sand rendering requires a mesh with valid UV0 coordinates.";
                return false;
            }

            MeshCollider mc = controller.GetComponent<MeshCollider>();
            if (mc == null)
            {
                errorMessage = "Missing MeshCollider. Mouse interactions require a MeshCollider on this GameObject.";
                return false;
            }

            return true;
        }
    }
}
