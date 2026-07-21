using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShapeTheState.Gameplay.World.Crowd;

public static class PopulationCrowdMeshBuilder
{
    public static Mesh CreateMesh(string name)
    {
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.MarkDynamic();
        return mesh;
    }

    public static Material CreateRuntimeMaterial(Material source)
    {
        if (source == null)
            return null;

        var mat = new Material(source);
        mat.SetColor(ShadowColorId, source.HasColor(ShadowColorId) ? source.GetColor(ShadowColorId) : new Color(0, 0, 0, 0.35f));
        mat.SetColor(NightGlowColorId, source.HasColor(NightGlowColorId) ? source.GetColor(NightGlowColorId) : new Color(1, 0.85f, 0.5f, 0.6f));
        mat.SetFloat(NightGlowAmountId, 0f);
        mat.SetFloat(NightGlowRadiusId, source.HasFloat(NightGlowRadiusId) ? source.GetFloat(NightGlowRadiusId) : 0.8f);
        return mat;
    }

    public static void ApplySpriteTextures(Material runtimeMaterial, Sprite[] sprites,
        out Vector2[] uvMin, out Vector2[] uvMax, out float[] aspects, out int spriteCount)
    {
        var uvMinList   = new List<Vector2>();
        var uvMaxList   = new List<Vector2>();
        var aspectList  = new List<float>();
        Texture sharedTexture = null;

        if (sprites != null)
        {
            foreach (var sprite in sprites)
            {
                if (sprite == null)
                    continue;

                var texture = sprite.texture;
                if (sharedTexture == null)
                {
                    sharedTexture = texture;
                }
                else if (texture != sharedTexture)
                {
                    Debug.LogWarning(
                        $"[PopulationCrowdRenderer] Sprite '{sprite.name}' uses a different texture " +
                        "than the first sprite and was skipped. Put all crowd sprites on one atlas.");
                    continue;
                }

                var rect = sprite.textureRect;
                uvMinList.Add(new Vector2(rect.x / texture.width, rect.y / texture.height));
                uvMaxList.Add(new Vector2((rect.x + rect.width) / texture.width, (rect.y + rect.height) / texture.height));
                aspectList.Add(rect.width / rect.height);
            }
        }

        if (uvMinList.Count == 0)
        {
            uvMinList.Add(Vector2.zero);
            uvMaxList.Add(Vector2.one);
            aspectList.Add(1f);
        }
        else
        {
            runtimeMaterial.mainTexture = sharedTexture;
        }

        uvMin       = uvMinList.ToArray();
        uvMax       = uvMaxList.ToArray();
        aspects     = aspectList.ToArray();
        spriteCount = uvMin.Length;
    }

    public static void SetupRenderer(
        MeshFilter meshFilter, MeshRenderer meshRenderer,
        Mesh mesh, Material runtimeMaterial,
        int sortingLayerID, int orderInLayer)
    {
        meshFilter.sharedMesh = mesh;
        meshRenderer.sharedMaterial = runtimeMaterial;
        meshRenderer.sortingLayerID = sortingLayerID;
        meshRenderer.sortingOrder = orderInLayer;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    public static void ApplySortingLayer(MeshRenderer renderer, int sortingLayerID, int orderInLayer)
    {
        if (renderer == null)
            return;

        renderer.sortingLayerID = sortingLayerID;
        renderer.sortingOrder = orderInLayer;
    }

    public static Bounds AreaBounds(Rect areaRect)
    {
        return new Bounds(areaRect.center, new Vector3(areaRect.width, areaRect.height, 1f));
    }

    public static void RebuildMesh(
        Mesh mesh,
        PopulationCrowdData data,
        Rect areaBounds,
        int visibleCount,
        Vector3[] vertices, Vector2[] uvs, Vector2[] flags, Vector2[] localUvs, int[] indices,
        Vector2[] spriteUvMin, Vector2[] spriteUvMax, float[] spriteAspects, int spriteCount,
        bool spriteFacesRight,
        bool castShadows, Vector2 shadowSize, Vector2 shadowOffset,
        bool enableNightGlow, float nightGlowScale, Vector2 nightGlowOffset,
        float scaleAtBottom, float scaleAtTop)
    {
        if (visibleCount == 0)
        {
            mesh.Clear();
            mesh.bounds = AreaBounds(areaBounds);
            return;
        }

        var order = data.Order;
        var positions = data.Positions;
        var facingLeft = data.FacingLeft;
        var spriteIndex = data.SpriteIndex;
        var hasNightLight = data.HasNightLight;

        float ySpan = Mathf.Max(0.0001f, areaBounds.height);
        float yMin  = areaBounds.yMin;

        int shadowCount = castShadows ? visibleCount : 0;

        int litCount = 0;
        if (enableNightGlow)
        {
            for (int i = 0; i < visibleCount; i++)
                if (hasNightLight[order[i]])
                    litCount++;
        }

        // --- shadow layer ---
        for (int slot = 0; slot < shadowCount; slot++)
        {
            int i  = order[slot];
            int si = spriteIndex[i];

            float yNorm = Mathf.Clamp01((positions[i].y - yMin) / ySpan);
            float scale = Mathf.Lerp(scaleAtBottom, scaleAtTop, yNorm);
            float halfH = 0.5f * scale;

            float cx = positions[i].x + shadowOffset.x * scale;
            float cy = (positions[i].y - halfH) + shadowOffset.y * scale;
            float halfW = 0.5f * scale * spriteAspects[si] * shadowSize.x;
            float halfX = 0.5f * scale * shadowSize.y;

            BuildQuad(vertices, uvs, flags, localUvs, indices, slot,
                cx, cy, halfW, halfX,
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(1, 0));
        }

        // --- glow layer ---
        int litIndex = 0;
        for (int slot = 0; slot < visibleCount; slot++)
        {
            int i = order[slot];
            if (!hasNightLight[i])
                continue;

            int si = spriteIndex[i];

            float yNorm = Mathf.Clamp01((positions[i].y - yMin) / ySpan);
            float scale = Mathf.Lerp(scaleAtBottom, scaleAtTop, yNorm);
            float halfX = 0.5f * scale * spriteAspects[si] * nightGlowScale;
            float halfY = 0.5f * scale * nightGlowScale;

            float cx = positions[i].x + nightGlowOffset.x * scale;
            float cy = positions[i].y + nightGlowOffset.y * scale;

            BuildQuad(vertices, uvs, flags, localUvs, indices, shadowCount + litIndex,
                cx, cy, halfX, halfY,
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(2, 0));

            litIndex++;
        }

        // --- sprite layer ---
        int glowCount = litIndex;
        for (int slot = 0; slot < visibleCount; slot++)
        {
            int i  = order[slot];
            int si = spriteIndex[i];

            Vector2 uvMin = spriteUvMin[si];
            Vector2 uvMax = spriteUvMax[si];

            bool mirror = facingLeft[i] != spriteFacesRight;

            float yNorm = Mathf.Clamp01((positions[i].y - yMin) / ySpan);
            float scale = Mathf.Lerp(scaleAtBottom, scaleAtTop, yNorm);
            float halfW = 0.5f * scale * spriteAspects[si];
            float halfH = 0.5f * scale;

            float uLeft  = mirror ? uvMax.x : uvMin.x;
            float uRight = mirror ? uvMin.x : uvMax.x;

            int v = (shadowCount + glowCount + slot) * 4;
            vertices[v + 0] = new Vector3(positions[i].x - halfW, positions[i].y - halfH, 0);
            vertices[v + 1] = new Vector3(positions[i].x + halfW, positions[i].y - halfH, 0);
            vertices[v + 2] = new Vector3(positions[i].x + halfW, positions[i].y + halfH, 0);
            vertices[v + 3] = new Vector3(positions[i].x - halfW, positions[i].y + halfH, 0);

            uvs[v + 0] = new Vector2(uLeft, uvMin.y);
            uvs[v + 1] = new Vector2(uRight, uvMin.y);
            uvs[v + 2] = new Vector2(uRight, uvMax.y);
            uvs[v + 3] = new Vector2(uLeft, uvMax.y);

            flags[v + 0] = Vector2.zero;
            flags[v + 1] = Vector2.zero;
            flags[v + 2] = Vector2.zero;
            flags[v + 3] = Vector2.zero;

            localUvs[v + 0] = new Vector2(0, 0);
            localUvs[v + 1] = new Vector2(1, 0);
            localUvs[v + 2] = new Vector2(1, 1);
            localUvs[v + 3] = new Vector2(0, 1);

            int t = (shadowCount + glowCount + slot) * 6;
            indices[t + 0] = v + 0;
            indices[t + 1] = v + 2;
            indices[t + 2] = v + 1;
            indices[t + 3] = v + 0;
            indices[t + 4] = v + 3;
            indices[t + 5] = v + 2;
        }

        int totalQuads   = visibleCount + shadowCount + glowCount;
        int vertexCount  = totalQuads * 4;
        int indexCount   = totalQuads * 6;

        mesh.Clear();
        mesh.SetVertices(vertices, 0, vertexCount);
        mesh.SetUVs(0, uvs, 0, vertexCount);
        mesh.SetUVs(1, flags, 0, vertexCount);
        mesh.SetUVs(2, localUvs, 0, vertexCount);
        mesh.SetIndices(indices, 0, indexCount, MeshTopology.Triangles, 0);
        mesh.bounds = AreaBounds(areaBounds);
    }

    private static void BuildQuad(
        Vector3[] vertices, Vector2[] uvs, Vector2[] flags, Vector2[] localUvs, int[] indices,
        int quadIndex,
        float cx, float cy, float halfW, float halfH,
        Vector2 uv0, Vector2 uv1, Vector2 flag)
    {
        int v = quadIndex * 4;

        vertices[v + 0] = new Vector3(cx - halfW, cy - halfH, 0);
        vertices[v + 1] = new Vector3(cx + halfW, cy - halfH, 0);
        vertices[v + 2] = new Vector3(cx + halfW, cy + halfH, 0);
        vertices[v + 3] = new Vector3(cx - halfW, cy + halfH, 0);

        uvs[v + 0] = new Vector2(uv0.x, uv0.y);
        uvs[v + 1] = new Vector2(uv1.x, uv0.y);
        uvs[v + 2] = new Vector2(uv1.x, uv1.y);
        uvs[v + 3] = new Vector2(uv0.x, uv1.y);

        flags[v + 0] = flag;
        flags[v + 1] = flag;
        flags[v + 2] = flag;
        flags[v + 3] = flag;

        localUvs[v + 0] = new Vector2(0, 0);
        localUvs[v + 1] = new Vector2(1, 0);
        localUvs[v + 2] = new Vector2(1, 1);
        localUvs[v + 3] = new Vector2(0, 1);

        int t = quadIndex * 6;
        indices[t + 0] = v + 0;
        indices[t + 1] = v + 2;
        indices[t + 2] = v + 1;
        indices[t + 3] = v + 0;
        indices[t + 4] = v + 3;
        indices[t + 5] = v + 2;
    }

    private static readonly int ShadowColorId     = Shader.PropertyToID("_ShadowColor");
    private static readonly int NightGlowColorId  = Shader.PropertyToID("_NightGlowColor");
    private static readonly int NightGlowAmountId = Shader.PropertyToID("_NightGlowAmount");
    private static readonly int NightGlowRadiusId = Shader.PropertyToID("_NightGlowRadius");
}
