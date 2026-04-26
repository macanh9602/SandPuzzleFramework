using System.Collections.Generic;
using UnityEngine;
using MCP.SandFramework.Runtime.Data;

namespace MCP.SandFramework.Runtime.Core
{
    public class SandEraserSystem
    {
        private SandGrid grid;
        private InteractionManager interactionManager;

        private readonly Queue<int> pendingEraseIndices = new Queue<int>();
        private readonly HashSet<int> indicesInQueue = new HashSet<int>();
        private readonly List<Vector2> eraserGuides = new List<Vector2>();

        public IReadOnlyList<Vector2> EraserGuides => eraserGuides;

        public SandEraserSystem(SandGrid grid, InteractionManager interactionManager)
        {
            this.grid = grid;
            this.interactionManager = interactionManager;
        }

        public void ClearQueue()
        {
            pendingEraseIndices.Clear();
            indicesInQueue.Clear();
        }

        public void ClearGuides()
        {
            eraserGuides.Clear();
        }

        public bool ProcessDelayedErasing(bool useDelayedErasing, int particlesPerFrame, Color32 emptyCellColor, out int countErased)
        {
            countErased = 0;
            if (pendingEraseIndices.Count == 0) return false;

            int toProcess = useDelayedErasing ? particlesPerFrame : pendingEraseIndices.Count;

            while (pendingEraseIndices.Count > 0 && countErased < toProcess)
            {
                int index = pendingEraseIndices.Dequeue();
                indicesInQueue.Remove(index);

                grid.SetParticleByIndex(index, SandGrid.CreateEmptyParticle(emptyCellColor));
                countErased++;
            }

            return countErased > 0;
        }

        public bool TryEraseFromWorldRay(Ray ray, float maxDistance, bool justCheckLowestRow)
        {
            if (interactionManager == null || grid == null || !grid.IsCreated) return false;

            List<int> indices = interactionManager.GetIndicesToEraseFromWorldRay(ray, maxDistance, justCheckLowestRow);

            foreach (int idx in indices)
            {
                if (indicesInQueue.Add(idx)) pendingEraseIndices.Enqueue(idx);
            }

            return indices.Count > 0;
        }

        public int TryEraseByColorFromWorldRay(Ray ray, float maxDistance, Color32 targetColor, out Vector2 relativePosition, out Vector3 worldPosition, bool justCheckLowestRow, int maxParticlesToErase, Color32 emptyCellColor, int maxEraserGuides)
        {
            relativePosition = Vector2.zero;
            worldPosition = Vector3.zero;

            if (interactionManager == null || grid == null || !grid.IsCreated) return 0;

            List<int> indices = interactionManager.GetIndicesByColorFromWorldRay(ray, maxDistance, targetColor, out relativePosition, out worldPosition, justCheckLowestRow);
            int actuallyErasedCount = 0;

            foreach (int idx in indices)
            {
                Particle p = grid.GetParticleByIndex(idx);
                if (!p.IsEmpty)
                {
                    grid.SetParticleByIndex(idx, SandGrid.CreateEmptyParticle(emptyCellColor));
                    actuallyErasedCount++;

                    if (indicesInQueue.Contains(idx))
                    {
                        indicesInQueue.Remove(idx);
                    }

                    if (maxParticlesToErase > 0 && actuallyErasedCount >= maxParticlesToErase)
                    {
                        break;
                    }
                }
            }

            if (actuallyErasedCount > 0)
            {
                PushEraserGuide(relativePosition, maxEraserGuides);
            }

            return actuallyErasedCount;
        }

        private void PushEraserGuide(Vector2 relativePosition, int maxGuides)
        {
            if (grid == null || !grid.IsCreated) return;
            float maxX = grid.Width - 1;
            float maxY = grid.Height - 1;
            Vector2 gridPosition = new Vector2(Mathf.Clamp(relativePosition.x * maxX, 0f, maxX), Mathf.Clamp(relativePosition.y * maxY, 0f, maxY));
            eraserGuides.Add(gridPosition);
            if (eraserGuides.Count > maxGuides) eraserGuides.RemoveRange(0, eraserGuides.Count - maxGuides);
        }

        public Unity.Collections.NativeArray<Vector2> BuildEraserGuidesNative()
        {
            if (eraserGuides.Count == 0) return default;
            var nativeGuides = new Unity.Collections.NativeArray<Vector2>(eraserGuides.Count, Unity.Collections.Allocator.TempJob);
            for (int i = 0; i < eraserGuides.Count; i++) nativeGuides[i] = eraserGuides[i];
            return nativeGuides;
        }
    }
}

