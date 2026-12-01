using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Depth-tested rarity halo; no extra realtime lights per item.</summary>
[DisallowMultipleComponent]
public sealed class ScrapLootGlow : MonoBehaviour
{
    private static Mesh quad, upright;
    private static Material material;
    private MeshRenderer halo;
    private readonly MeshRenderer[] beams = new MeshRenderer[2];
    private ParticleSystem sparks;
    private MaterialPropertyBlock properties;
    private Color color;
    private Vector3 ground;
    private Quaternion groundRotation;
    private float radius, phase, height;

    private void OnEnable()
    {
        // Runtime children survive an Editor reload; readonly arrays and property blocks do not.
        if (!halo) { var node = transform.Find("Brillo de rareza"); if (node) halo = node.GetComponent<MeshRenderer>(); }
        for (int i = 0; i < beams.Length; i++)
            if (!beams[i]) { var node = transform.Find("Columna de rareza " + i); if (node) beams[i] = node.GetComponent<MeshRenderer>(); }
        if (!sparks) { var node = transform.Find("Particulas de rareza"); if (node) sparks = node.GetComponent<ParticleSystem>(); }
        if (properties == null) properties = new MaterialPropertyBlock();
    }

    public void Configure(ScrapRarity rarity, float size = .29f)
    {
        color = ScrapUpgradeItem.RarityColor(rarity);
        radius = size;
        height = 1.05f + (int)rarity * .13f;
        phase = Random.value * Mathf.PI * 2f;
        if (!halo)
        {
            if (!material) material = Resources.Load<Material>("ScrapWorld/LootGlow");
            if (!material) return;
            if (!quad)
            {
                quad = new Mesh { name = "Loot halo quad" };
                quad.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
                quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                quad.RecalculateBounds();
                upright = new Mesh { name = "Loot light column" };
                upright.vertices = new[] { new Vector3(-.5f, 0, 0), new Vector3(-.5f, 1, 0), new Vector3(.5f, 1, 0), new Vector3(.5f, 0, 0) };
                upright.uv = quad.uv;
                upright.triangles = quad.triangles;
                upright.colors = quad.colors;
                upright.RecalculateBounds();
            }
            var node = new GameObject("Brillo de rareza", typeof(MeshFilter), typeof(MeshRenderer));
            node.transform.SetParent(transform, false);
            node.layer = gameObject.layer;
            node.GetComponent<MeshFilter>().sharedMesh = quad;
            halo = node.GetComponent<MeshRenderer>();
            halo.sharedMaterial = material;
            halo.shadowCastingMode = ShadowCastingMode.Off;
            halo.receiveShadows = false;
            halo.lightProbeUsage = LightProbeUsage.Off;
            properties = new MaterialPropertyBlock();
            for (int i = 0; i < beams.Length; i++)
            {
                var beam = new GameObject("Columna de rareza " + i, typeof(MeshFilter), typeof(MeshRenderer));
                beam.transform.SetParent(transform, false);
                beam.layer = gameObject.layer;
                beam.GetComponent<MeshFilter>().sharedMesh = upright;
                beams[i] = beam.GetComponent<MeshRenderer>();
                beams[i].sharedMaterial = material;
                beams[i].shadowCastingMode = ShadowCastingMode.Off;
                beams[i].receiveShadows = false;
                beams[i].lightProbeUsage = LightProbeUsage.Off;
            }
            CreateSparks();
        }
        ground = GroundPosition(transform.position, transform, out var normal) + normal * .018f;
        groundRotation = Quaternion.FromToRotation(Vector3.up, normal);
        if (sparks) sparks.transform.position = ground + Vector3.up * .08f;
        Apply();
    }

    private void CreateSparks()
    {
        var node = new GameObject("Particulas de rareza");
        node.transform.SetParent(transform, false);
        node.layer = gameObject.layer;
        sparks = node.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sparks.main;
        main.loop = true;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, .6f);
        main.startSize = new ParticleSystem.MinMaxCurve(.035f, .07f);
        main.startColor = Color.white;
        main.maxParticles = 12;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
        var emission = sparks.emission;
        emission.rateOverTime = 4f;
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 8f;
        shape.radius = .12f;
        shape.rotation = new Vector3(-90, 0, 0);
        var lifetime = sparks.colorOverLifetime;
        lifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.85f, .15f), new GradientAlphaKey(0, 1) });
        lifetime.color = gradient;
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        sparks.Play();
    }

    public static Vector3 GroundPosition(Vector3 position, Transform ignore, out Vector3 normal)
    {
        normal = Vector3.up;
        float nearest = float.PositiveInfinity;
        Vector3 result = position;
        foreach (var hit in Physics.RaycastAll(position + Vector3.up * 1.2f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if ((ignore && hit.transform.IsChildOf(ignore)) || hit.normal.y < .6f ||
                hit.collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() ||
                hit.collider.GetComponentInParent<ScrapFirstPersonPlayer>() || hit.distance >= nearest) continue;
            nearest = hit.distance;
            result = hit.point;
            normal = hit.normal;
        }
        return result;
    }

    private void LateUpdate() => Apply();

    private void Apply()
    {
        if (!halo) return;
        if (properties == null) properties = new MaterialPropertyBlock();
        float pulse = Mathf.Sin(Time.time * 1.7f + phase);
        halo.transform.SetPositionAndRotation(ground, groundRotation);
        float scale = radius * (1 + pulse * .035f);
        Vector3 parentScale = transform.lossyScale;
        halo.transform.localScale = new Vector3(scale / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
            scale / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), scale / Mathf.Max(.001f, Mathf.Abs(parentScale.z)));
        properties.SetColor("_Tint", color);
        properties.SetFloat("_Strength", 1.5f + pulse * .18f);
        properties.SetFloat("_Shape", 0);
        halo.SetPropertyBlock(properties);
        properties.SetFloat("_Shape", 1);
        properties.SetFloat("_Strength", .85f + pulse * .1f);
        for (int i = 0; i < beams.Length; i++)
        {
            if (!beams[i]) continue;
            beams[i].transform.SetPositionAndRotation(ground, Quaternion.Euler(0, phase * Mathf.Rad2Deg + i * 90, 0));
            beams[i].transform.localScale = new Vector3(.22f / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                height / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), 1f / Mathf.Max(.001f, Mathf.Abs(parentScale.z)));
            beams[i].SetPropertyBlock(properties);
        }
        if (sparks)
        {
            properties.SetFloat("_Shape", 2);
            properties.SetFloat("_Strength", 1f);
            sparks.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(properties);
        }
    }
}
