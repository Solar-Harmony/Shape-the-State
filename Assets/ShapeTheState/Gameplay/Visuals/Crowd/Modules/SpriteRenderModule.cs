using System;
using ShapeTheState.Crowd;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class SpriteRenderModuleConfig : CrowdModule
{
    public bool SpriteFacesRight = true;

    public override string DisplayName => "Sprite Render";
}

public class SpriteRenderModule : CrowdModuleService<SpriteRenderModuleConfig>
{
    protected override void OnBuildQuads(CrowdContext ctx, QuadBuilder builder, SpriteRenderModuleConfig config)
    {
        int visible = ctx.VisibleCount[0];
        var order = ctx.Order;
        var positions = ctx.Positions;
        var facingLeft = ctx.FacingLeft;
        var spriteIndex = ctx.SpriteIndex;
        var scales = ctx.PerInstanceScale;
        var aspects = ctx.SpriteAspects;
        var uvMin = ctx.SpriteUvMin;
        var uvMax = ctx.SpriteUvMax;

        for (int slot = 0; slot < visible; slot++)
        {
            int i = order[slot];
            int si = spriteIndex[i];

            float scale = scales[i];
            float aspect = aspects != null && si < aspects.Length ? aspects[si] : 1f;
            float halfW = 0.5f * scale * aspect;
            float halfH = 0.5f * scale;

            bool mirror = facingLeft[i] != config.SpriteFacesRight;

            Vector2 uv0 = uvMin != null && si < uvMin.Length ? uvMin[si] : Vector2.zero;
            Vector2 uv1 = uvMax != null && si < uvMax.Length ? uvMax[si] : Vector2.one;

            builder.AddQuad(
                new Vector3(positions[i].x, positions[i].y, 0),
                halfW, halfH,
                uv0, uv1,
                Vector2.zero,
                mirror);
        }
    }
}
