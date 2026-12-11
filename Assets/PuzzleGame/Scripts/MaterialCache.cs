using System.Collections.Generic;
using UnityEngine;

// Creates colored materials at runtime. Works with both Built-in and URP projects,
// because it copies the default material that Unity gives to primitives.
public static class MaterialCache
{
    static Material baseMaterial;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStatics()
    {
        cache.Clear();
        baseMaterial = null;
    }

    public static Material Get(Color color, float glow = 0f)
    {
        string key = ColorUtility.ToHtmlStringRGBA(color) + "_" + glow.ToString("0.00");
        Material mat;
        if (cache.TryGetValue(key, out mat) && mat != null) return mat;

        if (baseMaterial == null)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMaterial = tmp.GetComponent<Renderer>().sharedMaterial;
            Object.DestroyImmediate(tmp);

            if (baseMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                baseMaterial = new Material(shader);
            }
        }

        mat = new Material(baseMaterial);
        mat.name = "Mat_" + key;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.25f);

        if (glow > 0f && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * glow);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        cache[key] = mat;
        return mat;
    }
}
