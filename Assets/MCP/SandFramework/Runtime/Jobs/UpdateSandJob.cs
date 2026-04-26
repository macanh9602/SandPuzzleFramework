using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

[BurstCompile]
struct UpdateSandJob : IJob
{
    public int width;
    public int height;
    public NativeArray<Particle> grid;
    public NativeReference<int> hasGridChanged;
    public int diagonalSlideChancePercent;
    public bool randomizeScanDirection;
    public uint frameSeed;
    public uint frameCount;
    //eraserPositions
    [ReadOnly] public NativeArray<Vector2> eraserPositions;
    public float suctionRadius;
    public float suctionStrength;

    public void Execute()
    {
        int dominantZone = GetDominantEraserZone();
        for (int y = 1; y < height; y++)
        {
            bool scanLeftToRight;

            if (dominantZone == 0)
            {
                // Left zone: always scan left -> right.
                scanLeftToRight = true;
            }
            else if (dominantZone == 2)
            {
                // Right zone: always scan right -> left.
                scanLeftToRight = false;
            }
            else if (dominantZone == 1)
            {
                // Center zone: switch scan direction every 2 frames.
                bool waveLeftToRight = ((frameCount / 2u) & 1u) == 0u;
                scanLeftToRight = waveLeftToRight;
            }
            else
            {
                scanLeftToRight = !randomizeScanDirection || Hash01((uint)y + frameSeed * 17u) < 0.5f;
            }

            if (scanLeftToRight)
            {
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    Particle p = grid[i];

                    if (p.Type == 1 && !p.IsUpdated)
                    {
                        UpdateParticle(x, y, i);
                    }
                }
            }
            else
            {
                for (int x = width - 1; x >= 0; x--)
                {
                    int i = y * width + x;
                    Particle p = grid[i];

                    if (p.Type == 1 && !p.IsUpdated)
                    {
                        UpdateParticle(x, y, i);
                    }
                }
            }
        }
    }

    int GetDominantEraserZone()
    {
        CountEraserZones(out int leftCount, out int centerCount, out int rightCount);

        if (leftCount == 0 && centerCount == 0 && rightCount == 0)
        {
            return -1;
        }

        if (leftCount > rightCount && leftCount >= centerCount)
        {
            return 0;
        }

        if (rightCount > leftCount && rightCount >= centerCount)
        {
            return 2;
        }

        return 1;
    }

    void CountEraserZones(out int leftCount, out int centerCount, out int rightCount)
    {
        leftCount = 0;
        centerCount = 0;
        rightCount = 0;

        if (eraserPositions.Length == 0)
        {
            return;
        }

        float maxX = Mathf.Max(0f, width - 1);
        float leftBoundary = maxX / 3f;
        float rightBoundary = maxX * 2f / 3f;

        for (int i = 0; i < eraserPositions.Length; i++)
        {
            float x = eraserPositions[i].x;
            if (x < leftBoundary)
            {
                leftCount++;
            }
            else if (x > rightBoundary)
            {
                rightCount++;
            }
            else
            {
                centerCount++;
            }
        }
    }

    bool GetSuctionBias(int x, int y, out int biasX)
    {
        biasX = 0;

        if (eraserPositions.Length == 0 || suctionRadius <= 0f)
        {
            return false;
        }

        float nearestDistSq = float.MaxValue;
        float targetX = x;

        for (int i = 0; i < eraserPositions.Length; i++)
        {
            float dx = eraserPositions[i].x - x;
            float dy = eraserPositions[i].y - y;
            // Ellipse makes suction reach higher upward while keeping lateral pull.
            float distSq = (dx * dx) + (dy * dy * 0.2f);

            if (distSq < nearestDistSq)
            {
                nearestDistSq = distSq;
                targetX = eraserPositions[i].x;
            }
        }

        float radiusSq = suctionRadius * suctionRadius;
        if (nearestDistSq > radiusSq)
        {
            return false;
        }

        if (targetX < x - 0.5f)
        {
            biasX = -1;
        }
        else if (targetX > x + 0.5f)
        {
            biasX = 1;
        }

        return true;
    }

    void UpdateParticle(int x, int y, int index)
    {
        int below = (y - 1) * width + x;
        int leftDown = x > 0 ? (y - 1) * width + (x - 1) : -1;
        int rightDown = x < width - 1 ? (y - 1) * width + (x + 1) : -1;

        bool canDown = grid[below].Type == 0;
        bool canLeft = leftDown >= 0 && grid[leftDown].Type == 0;
        bool canRight = rightDown >= 0 && grid[rightDown].Type == 0;

        bool isPulled = GetSuctionBias(x, y, out int biasX);

        // Let suction occasionally preempt gravity to produce smoother zone transitions.
        if (isPulled && biasX != 0)
        {
            float roll = Hash01((uint)(x * 961748941) ^ (uint)(y * 668265263) ^ frameSeed);
            if (roll < suctionStrength)
            {
                if (biasX < 0 && canLeft)
                {
                    Swap(index, leftDown);
                    return;
                }

                if (biasX > 0 && canRight)
                {
                    Swap(index, rightDown);
                    return;
                }
            }
        }

        if (canDown)
        {
            Swap(index, below);
            return;
        }

        if (!CanSlideDiagonally(x, y))
        {
            return;
        }

        if (!canLeft && !canRight)
        {
            return;
        }

        bool preferLeft;
        if (isPulled && biasX != 0)
        {
            preferLeft = biasX < 0;
        }
        else
        {
            preferLeft = Hash01((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ frameSeed) < 0.5f;
        }

        if (canLeft && canRight)
        {
            Swap(index, preferLeft ? leftDown : rightDown);
            return;
        }

        if (canLeft)
        {
            Swap(index, leftDown);
            return;
        }

        if (canRight)
        {
            Swap(index, rightDown);
        }
    }

    bool CanSlideDiagonally(int x, int y)
    {
        if (diagonalSlideChancePercent >= 100)
        {
            return true;
        }

        if (diagonalSlideChancePercent <= 0)
        {
            return false;
        }

        float roll = Hash01((uint)(x * 83492791) ^ (uint)(y * 2971215073) ^ frameSeed ^ 0x9E3779B9u);
        return roll <= diagonalSlideChancePercent * 0.01f;
    }

    float Hash01(uint value)
    {
        value ^= 2747636419u;
        value *= 2654435769u;
        value ^= value >> 16;
        value *= 2654435769u;
        value ^= value >> 16;
        return (value & 0x00FFFFFFu) / 16777215f;
    }

    void Swap(int a, int b)
    {
        Particle temp = grid[a];
        temp.IsUpdated = true;
        grid[a] = grid[b];
        grid[b] = temp;
        hasGridChanged.Value = 1;
    }
}

