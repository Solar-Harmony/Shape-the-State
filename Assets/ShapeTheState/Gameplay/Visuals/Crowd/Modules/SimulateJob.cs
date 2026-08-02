using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Crowd;

[BurstCompile]
public struct SimulateJob : IJob
{
    public NativeArray<Vector2> Positions;
    public NativeArray<Vector2> Targets;
    public NativeArray<float> Speeds;
    public NativeArray<bool> FacingLeft;
    public NativeArray<int> PoolIndices;
    [ReadOnly] public NativeArray<Vector2> TargetPool;
    public int ActiveCount;
    public float DeltaTime;
    public float ArriveDistance;
    public float MinSpeed;
    public float MaxSpeed;

    public void Execute()
    {
        float arriveSq = ArriveDistance * ArriveDistance;
        int poolSize = TargetPool.Length;

        for (int i = 0; i < ActiveCount; i++)
        {
            if (Speeds[i] <= 0f)
            {
                uint seed = (uint)(i * 0x9E3779B9u) | 1u;
                var rng = new Unity.Mathematics.Random(seed);
                Speeds[i] = MinSpeed + rng.NextFloat() * (MaxSpeed - MinSpeed);
            }

            Vector2 pos = Positions[i];
            Vector2 toTarget = Targets[i] - pos;
            float sqrMag = toTarget.x * toTarget.x + toTarget.y * toTarget.y;

            if (sqrMag <= arriveSq)
            {
                int idx = PoolIndices[i];
                uint seed = (uint)(i * 0x9E3779B9u + (uint)idx * 0x85EBCA6Bu) | 1u;
                var rng = new Unity.Mathematics.Random(seed);
                Targets[i] = TargetPool[rng.NextInt(0, poolSize)];
                PoolIndices[i] = idx + 1;

                toTarget = Targets[i] - pos;
                sqrMag = toTarget.x * toTarget.x + toTarget.y * toTarget.y;
            }

            float dist = math.sqrt(sqrMag);
            float stepDist = Speeds[i] * DeltaTime;

            if (stepDist >= dist)
            {
                pos = Targets[i];
            }
            else
            {
                float invDist = 1f / dist;
                pos.x += toTarget.x * invDist * stepDist;
                pos.y += toTarget.y * invDist * stepDist;
            }

            float dx = pos.x - Positions[i].x;
            if (dx > 0.0001f)
                FacingLeft[i] = false;
            else if (dx < -0.0001f)
                FacingLeft[i] = true;

            Positions[i] = pos;
        }
    }
}