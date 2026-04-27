using UnityEngine;
using MCP.SandFramework.Runtime.Core;

namespace MCP.SandFramework.Samples
{
    /// <summary>
    /// This script demonstrates how to integrate the SandPuzzleFramework into your own gameplay code.
    /// It covers common use-cases: 
    /// - Raycast erasing (Digging/ASMR cleaning)
    /// - Color-based erasing (Puzzle mechanics)
    /// - Data fetching
    /// </summary>
    public class IntegrationExamples : MonoBehaviour
    {
        [Header("Framework Reference")]
        [Tooltip("Drag the SandSim GameObject here. You should interact via this facade.")]
        public SandSimulationController sandSimulation;

        [Header("Example Settings")]
        public LayerMask eraseLayerMask;
        public float maxRayDistance = 100f;
        
        [Header("Color Puzzle Example")]
        public Color32 targetColorToErase;

        private void Start()
        {
            if (sandSimulation == null) sandSimulation = Object.FindFirstObjectByType<SandSimulationController>();
        }

        private void Update()
        {
            if (sandSimulation == null) return;

            // -------------------------------------------------------------
            // EXAMPLE A & C: Digging Gameplay / ASMR Cleaning (Left Click)
            // -------------------------------------------------------------
            if (Input.GetMouseButton(0))
            {
                // Create a ray from the camera through the mouse position
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

                // Optional: Adjust brush size at runtime based on player upgrades
                sandSimulation.Settings.eraseBrushRadius = 5;

                // Call the API: Erase sand where the ray hits the display mesh
                // Returns true if sand was actually erased
                bool didErase = sandSimulation.TryEraseFromWorldRay(ray, maxRayDistance, true);
                
                if (didErase)
                {
                    // You could trigger haptic feedback, sound effects, or score here!
                    // Debug.Log("Sand erased!");
                }
            }

            // -------------------------------------------------------------
            // EXAMPLE D: Puzzle Usage - Erase Specific Color Only (Right Click)
            // -------------------------------------------------------------
            if (Input.GetMouseButton(1))
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                
                // Call the API: Try to erase only particles matching 'targetColorToErase'
                // This is perfect for "Match-3" style or specific color cleaning tasks.
                int particlesErased = sandSimulation.TryEraseByColorFromWorldRay(
                    ray, 
                    maxRayDistance, 
                    targetColorToErase, 
                    out Vector2 hitUV, 
                    out Vector3 hitWorldPos, 
                    justCheckLowestRow: false, 
                    maxParticlesToErasePerClick: 10
                );

                if (particlesErased > 0)
                {
                    // Trigger particle effects at hitWorldPos!
                }
            }

            // -------------------------------------------------------------
            // EXAMPLE B: Reveal Hidden Object
            // -------------------------------------------------------------
            // A "Reveal" is just placing a standard Unity Sprite or 3D Model 
            // *BEHIND* the SandSimulationController's MeshRenderer.
            // As the player erases sand (using Example A), the object behind is revealed.
            // You can use 'SandRuntimeStatsProvider' to check how much sand is left to trigger a "Win" state.
        }

        /// <summary>
        /// Example of checking win condition based on remaining sand.
        /// </summary>
        public void CheckWinCondition()
        {
            var stats = sandSimulation.GetComponent<SandRuntimeStatsProvider>();
            if (stats != null)
            {
                // If less than 10% of sand remains, the player wins!
                if (stats.RemainingPercentage < 10f)
                {
                    Debug.Log("Level Complete! Hidden Object Fully Revealed!");
                }
            }
        }
    }
}
