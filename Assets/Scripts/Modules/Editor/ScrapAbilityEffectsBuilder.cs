using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ScrapAbilityEffectsBuilder
{
    private const string DirectoryPath = "Assets/Resources/ScrapAbilityFX";
    [MenuItem("SCRAP/Desarrollo/Preparar efectos de habilidades")]
    public static void CreateAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play para preparar los prefabs.");
        Directory.CreateDirectory(DirectoryPath); AssetDatabase.Refresh();
        string[] names = { "Pulse", "Shield", "ShieldHit", "Dash", "Jump", "Landing", "Cloak", "Muzzle" };
        foreach (var name in names)
        {
            string path = DirectoryPath + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
            string source = name == "Dash" || name == "Jump" || name == "Landing"
                ? "Assets/World/Effects/StationSteam.prefab" : "Assets/World/Effects/SurfaceImpact.prefab";
            var root = PrefabUtility.LoadPrefabContents(source);
            try
            {
                root.name = "SCRAP · " + name; root.transform.localScale = Vector3.one;
                foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = ps.main; main.loop = false; main.playOnAwake = false; main.stopAction = ParticleSystemStopAction.None;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.maxParticles = 48; main.duration = .6f; main.startDelay = 0; main.startLifetime = .45f;
                    main.startSpeed = name == "Dash" || name == "Jump" ? 2.8f : .8f;
                    main.startColor = name == "Landing" ? new Color(.57f, .54f, .42f, .25f) : new Color(.1f, .85f, .75f, .7f);
                    var emission = ps.emission; emission.rateOverTime = 0; emission.rateOverDistance = 0;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)(name == "Landing" ? 6 : 14)) });
                    var size = ps.sizeOverLifetime; size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .3f), new Keyframe(.2f, 1), new Keyframe(1, 0)));
                    var color = ps.colorOverLifetime; color.enabled = true; var gradient = new Gradient();
                    gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                        new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .08f), new GradientAlphaKey(0, 1) }); color.color = gradient;
                    var shape = ps.shape; shape.enabled = true;
                    bool plume = name == "Dash" || name == "Jump";
                    shape.shapeType = plume ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
                    shape.radius = plume ? .12f : name == "Cloak" || name == "Shield" ? .65f : .15f; shape.angle = 20;
                    main.startSize = name == "Landing" ? .35f : plume ? .15f : ps.name == "Particles" ? .06f : .3f;
                    if (ps.name == "Shockwave")
                    {
                        emission.SetBursts(new[] { new ParticleSystem.Burst(0, 1) }); shape.enabled = false; main.startSpeed = 0;
                        main.startSize = name == "Pulse" ? 2 : name == "Shield" ? 2.1f : .7f;
                        main.startLifetime = name == "Pulse" ? .55f : .4f;
                        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .05f, 1, 1));
                    }
                    if (name == "Pulse") { main.startSpeed = .35f; main.startSizeMultiplier *= .4f; if (ps.name == "Shockwave") main.startSize = 2; }
                    if (name == "Muzzle") { main.startLifetime = .065f; main.startSizeMultiplier *= .5f; emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)(ps.name == "Particles" ? 4 : 1)) }); }
                    var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false; renderer.renderingLayerMask = 3;
                }
                // The source assets already use the project's URP-converted materials.
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }
}
