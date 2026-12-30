using System;
using SolarHarmony.Crowd2D;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Crowd")]
public class ShadowImpostorModuleConfig : CrowdModule
{
    public Color ShadowColor = new(0f, 0f, 0f, 0.52f);
    public Vector2 ShadowSize = new(1.2f, 0.15f);
    public Vector2 ShadowOffset = new(0.11f, 0f);

    public override string DisplayName => "Shadow Impostors";
}

public class ShadowImpostorModule : CrowdModuleService<ShadowImpostorModuleConfig>
{
    private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");

    protected override void OnInitialize(CrowdContext ctx, ShadowImpostorModuleConfig config)
    {
        if (ctx.RuntimeMaterial != null)
            ctx.RuntimeMaterial.SetColor(ShadowColorId, config.ShadowColor);
    }

    protected override void OnBuildQuads(CrowdContext ctx, QuadBuilder builder, ShadowImpostorModuleConfig config)
    {
        int visible = ctx.VisibleCount[0];
        var order = ctx.Order;
        var positions = ctx.Positions;
        var spriteIndex = ctx.SpriteIndex;
        var scales = ctx.PerInstanceScale;
        var aspects = ctx.SpriteAspects;
        ctx.TryGet<TopologicalRoadGraphData>(out var graphData);

        for (int slot = 0; slot < visible; slot++)
        {
            int i = order[slot];
            int si = spriteIndex[i];

            float scale = scales[i];
            float aspect = aspects != null && si < aspects.Length ? aspects[si] : 1f;
            float halfW = 0.5f * scale * aspect * config.ShadowSize.x;
            float halfH = 0.5f * scale * config.ShadowSize.y;

            float cx = positions[i].x + config.ShadowOffset.x * scale;
            float cy = positions[i].y + config.ShadowOffset.y * scale;

            float opacity = graphData != null ? graphData.EntityOpacity[i] : 1f;

            builder.AddQuad(
                new Vector3(cx, cy, 0),
                halfW, halfH,
                Vector2.zero, Vector2.one,
                new Vector2(1, 0),
                alpha: opacity);
        }
    }

    protected override void OnValidate(CrowdContext ctx, ShadowImpostorModuleConfig config)
    {
        if (ctx.RuntimeMaterial != null)
            ctx.RuntimeMaterial.SetColor(ShadowColorId, config.ShadowColor);
    }
}
