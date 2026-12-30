using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Utils;
using SolarHarmony.Crowd2D;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Crowd")]
public class NightGlowModuleConfig : CrowdModule
{
    public Color GlowColor = new(0.88f, 0.58f, 0.17f, 0.45f);
    [Range(0.5f, 5f)] public float GlowScale = 0.75f;
    [Range(0.1f, 4f)] public float GlowRadius = 0.43f;
    public Vector2 GlowOffset = new(-0.27f, 0.18f);
    [Min(0.1f)] public float TransitionDuration = 2f;

    public override string DisplayName => "Night Glow";

    public override Type[] DependsOn => new[] { typeof(CrowdSpawnModuleConfig) };
}

public class NightGlowModule : CrowdModuleService<NightGlowModuleConfig>
{
    private readonly TimeOfDayService _timeOfDay;
    private CancellationTokenSource _cts;
    private NightGlowModuleConfig _config;
    private CrowdContext _ctx;
    private SpawnModuleData _spawnData;

    private static readonly int NightGlowColorId  = Shader.PropertyToID("_NightGlowColor");
    private static readonly int NightGlowAmountId = Shader.PropertyToID("_NightGlowAmount");
    private static readonly int NightGlowRadiusId = Shader.PropertyToID("_NightGlowRadius");

    public NightGlowModule(TimeOfDayService timeOfDay)
    {
        _timeOfDay = timeOfDay;
    }

    protected override void OnInitialize(CrowdContext ctx, NightGlowModuleConfig config)
    {
        _config = config;
        _ctx = ctx;

        if (ctx.RuntimeMaterial != null)
        {
            ctx.RuntimeMaterial.SetColor(NightGlowColorId, config.GlowColor);
            ctx.RuntimeMaterial.SetFloat(NightGlowRadiusId, config.GlowRadius);
            ctx.RuntimeMaterial.SetFloat(NightGlowAmountId,
                _timeOfDay?.CurrentPhase == TimeOfDayPhase.Night ? 1f : 0f);
        }

        if (_timeOfDay != null)
            _timeOfDay.OnPhaseChanged += OnPhaseChanged;
    }

    protected override void OnBuildQuads(CrowdContext ctx, QuadBuilder builder, NightGlowModuleConfig config)
    {
        if (ctx.RuntimeMaterial == null)
            return;

        float currentGlow = ctx.RuntimeMaterial.GetFloat(NightGlowAmountId);
        if (currentGlow < 0.001f)
            return;

        int visible = ctx.VisibleCount[0];
        var order = ctx.Order;
        var positions = ctx.Positions;
        var spriteIndex = ctx.SpriteIndex;
        var scales = ctx.PerInstanceScale;
        var aspects = ctx.SpriteAspects;
        if (!ctx.TryGet<SpawnModuleData>(out _spawnData))
            return;

        var hasNightLight = _spawnData.HasNightLight;
        ctx.TryGet<TopologicalRoadGraphData>(out var graphData);

        for (int slot = 0; slot < visible; slot++)
        {
            int i = order[slot];
            if (!hasNightLight[i])
                continue;

            int si = spriteIndex[i];

            float scale = scales[i];
            float aspect = aspects != null && si < aspects.Length ? aspects[si] : 1f;
            float halfW = 0.5f * scale * aspect * config.GlowScale;
            float halfH = 0.5f * scale * config.GlowScale;

            float cx = positions[i].x + config.GlowOffset.x * scale;
            float cy = positions[i].y + config.GlowOffset.y * scale;

            float opacity = graphData != null ? graphData.EntityOpacity[i] : 1f;

            builder.AddQuad(
                new Vector3(cx, cy, 0),
                halfW, halfH,
                Vector2.zero, Vector2.one,
                new Vector2(2, 0),
                alpha: opacity);
        }
    }

    protected override void OnDispose(CrowdContext ctx, NightGlowModuleConfig config)
    {
        if (_timeOfDay != null)
            _timeOfDay.OnPhaseChanged -= OnPhaseChanged;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _spawnData = null;
    }

    protected override void OnValidate(CrowdContext ctx, NightGlowModuleConfig config)
    {
        if (ctx.RuntimeMaterial != null)
        {
            ctx.RuntimeMaterial.SetColor(NightGlowColorId, config.GlowColor);
            ctx.RuntimeMaterial.SetFloat(NightGlowRadiusId, config.GlowRadius);
        }
    }

    private void OnPhaseChanged(TimeOfDayPhase phase)
    {
        float target = phase == TimeOfDayPhase.Night ? 1f : 0f;
        TweenToTarget(target).Forget();
    }

    private async UniTaskVoid TweenToTarget(float target)
    {
        if (_ctx?.RuntimeMaterial == null)
            return;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        float start = _ctx.RuntimeMaterial.GetFloat(NightGlowAmountId);

        await TweenUtils.TweenAsync(_config.TransitionDuration, t =>
        {
            if (_ctx.RuntimeMaterial != null)
                _ctx.RuntimeMaterial.SetFloat(NightGlowAmountId, Mathf.Lerp(start, target, t));
        }, ct);

        if (_ctx.RuntimeMaterial != null)
            _ctx.RuntimeMaterial.SetFloat(NightGlowAmountId, target);
    }
}
