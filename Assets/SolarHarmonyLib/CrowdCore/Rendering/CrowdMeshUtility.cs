using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SolarHarmony.Crowd2D;

public static class CrowdMeshUtility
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
                        $"[Crowd] Sprite '{sprite.name}' uses a different texture than the first sprite and was skipped.");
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

    public static Bounds AreaBounds(Rect areaRect)
    {
        return new Bounds(areaRect.center, new Vector3(areaRect.width, areaRect.height, 1f));
    }

    private static readonly int ShadowColorId     = Shader.PropertyToID("_ShadowColor");
    private static readonly int NightGlowColorId  = Shader.PropertyToID("_NightGlowColor");
    private static readonly int NightGlowAmountId = Shader.PropertyToID("_NightGlowAmount");
    private static readonly int NightGlowRadiusId = Shader.PropertyToID("_NightGlowRadius");
}
