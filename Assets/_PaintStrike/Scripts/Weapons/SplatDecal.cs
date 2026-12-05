using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A flat paint mark placed on a surface where a paintball hit.
/// Only a limited number stay in the scene (oldest ones are removed) to keep FPS high.
/// </summary>
public class SplatDecal : MonoBehaviour
{
    public Material[] variants;          // different splat shapes
    public float lifeTime = 25f;
    public static int MaxSplats = 120;   // lowered on Low graphics

    static readonly Queue<SplatDecal> active = new Queue<SplatDecal>();

    public static void Spawn(SplatDecal prefab, Vector3 point, Vector3 normal, Color color, Transform parent)
    {
        // place a tiny bit above the surface so it does not flicker (z-fighting)
        Quaternion rot = Quaternion.LookRotation(-normal) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        SplatDecal s = Instantiate(prefab, point + normal * 0.015f, rot);
        float size = Random.Range(0.45f, 0.85f);
        s.transform.localScale = new Vector3(size, size, size);
        s.Setup(color);

        active.Enqueue(s);
        while (active.Count > MaxSplats)
        {
            SplatDecal old = active.Dequeue();
            if (old != null) Destroy(old.gameObject);
        }
    }

    void Setup(Color color)
    {
        var r = GetComponent<Renderer>();
        if (variants != null && variants.Length > 0) r.sharedMaterial = variants[Random.Range(0, variants.Length)];
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        r.SetPropertyBlock(block);
        Destroy(gameObject, lifeTime);
    }
}
