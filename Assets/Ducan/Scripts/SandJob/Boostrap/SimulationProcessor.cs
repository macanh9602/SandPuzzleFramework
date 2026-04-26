using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace SandJob.Boostrap
{
    /// <summary>
    /// Manages the physics simulation job pipeline.
    /// Orchestrates UpdateSandJob → ResetUpdateFlagJob execution with proper dependency chaining.
    /// </summary>
    public class SimulationProcessor
    {
        private SandGrid grid;
        private int diagonalSlideChancePercent;
        private bool randomizeScanDirection;
        private int randomSeed;
        private float suctionRadius;
        private float suctionStrength;

        public SimulationProcessor(
            SandGrid grid,
            int diagonalSlidePercent,
            bool randomizeScan,
            int seed,
            float suctionRadius,
            float suctionStrength)
        {
            this.grid = grid;
            this.diagonalSlideChancePercent = diagonalSlidePercent;
            this.randomizeScanDirection = randomizeScan;
            this.randomSeed = seed;
            this.suctionRadius = suctionRadius;
            this.suctionStrength = suctionStrength;
        }

        /// <summary>
        /// Update simulation settings.
        /// </summary>
        public void UpdateSettings(int diagonalSlidePercent, bool randomizeScan, int seed, float suctionRadius, float suctionStrength)
        {
            this.diagonalSlideChancePercent = diagonalSlidePercent;
            this.randomizeScanDirection = randomizeScan;
            this.randomSeed = seed;
            this.suctionRadius = suctionRadius;
            this.suctionStrength = suctionStrength;
        }

        /// <summary>
        /// Execute simulation for given number of substeps.
        /// Returns whether grid was modified.
        /// </summary>
        public bool Simulate(int substeps, uint frameCount, NativeArray<Vector2> eraserPositions, bool enableEraserZoneDebug, out NativeReference<int> gridChangedRef)
        {
            gridChangedRef = new NativeReference<int>(Allocator.TempJob);
            gridChangedRef.Value = 0;

            if (grid == null || !grid.IsCreated)
                return false;

            bool createdTemporaryEraserArray = false;
            if (!eraserPositions.IsCreated)
            {
                // Tạo một mảng rỗng tạm thời để Job không bị crash
                eraserPositions = new NativeArray<Vector2>(0, Allocator.TempJob);
                createdTemporaryEraserArray = true;
            }

            JobHandle chain = default;

            // Run substeps with job chaining
            for (int step = 0; step < substeps; step++)
            {
                var updateJob = new UpdateSandJob
                {
                    width = grid.Width,
                    height = grid.Height,
                    grid = grid.ParticleGrid,
                    hasGridChanged = gridChangedRef,
                    diagonalSlideChancePercent = diagonalSlideChancePercent,
                    randomizeScanDirection = randomizeScanDirection,
                    frameSeed = (uint)(randomSeed + frameCount * 73856093 + step * 19349663),
                    frameCount = frameCount,
                    eraserPositions = eraserPositions,
                    suctionRadius = suctionRadius,
                    suctionStrength = suctionStrength,
                };

                JobHandle updateHandle = updateJob.Schedule(chain);

                var resetJob = new ResetUpdateFlagJob
                {
                    grid = grid.ParticleGrid
                };

                chain = resetJob.Schedule(grid.ParticleGrid.Length, 64, updateHandle);
            }

            // Wait for all jobs to complete
            chain.Complete();

            if (createdTemporaryEraserArray && eraserPositions.IsCreated)
            {
                eraserPositions.Dispose();
            }

            return gridChangedRef.Value != 0;
        }

    }
}
