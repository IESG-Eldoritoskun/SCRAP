using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// A shared model is rendered only once; inventory refreshes reuse the texture.
public sealed class ScrapItemModelPreview : MonoBehaviour
{
    private const int Layer = 9;
    private const uint Lighting = 128;
    private readonly Dictionary<GameObject, RenderTexture> textures = new Dictionary<GameObject, RenderTexture>();

    public Texture GetTexture(ScrapUpgradeItem item)
    {
        if (!item || !item.inventoryModel) return null;
        if (textures.TryGetValue(item.inventoryModel, out var cached)) return cached;
        var stage = new GameObject("SCRAP · Estudio de objeto");
        stage.SetActive(false);
        stage.transform.position = new Vector3(-10000, 10000, -10000);
        RenderTexture texture = null;
        try
        {
            var model = Instantiate(item.inventoryModel, stage.transform, false);
            model.SetActive(true);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
            foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var light in model.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var camera in model.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var audio in model.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return null;
            foreach (var renderer in renderers)
            {
                renderer.renderingLayerMask = Lighting;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            stage.SetActive(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float radius = Mathf.Max(bounds.extents.magnitude, .01f);
            // Normalize only this disposable copy so lighting is independent of asset units.
            model.transform.localScale /= radius;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            radius = Mathf.Max(bounds.extents.magnitude, .01f);
            var go = new GameObject("Cámara de objeto", typeof(Camera));
            go.transform.SetParent(stage.transform, false);
            var previewCamera = go.GetComponent<Camera>();
            previewCamera.enabled = false;
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = radius * 1.08f;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.cullingMask = 1 << Layer;
            previewCamera.nearClipPlane = Mathf.Max(.001f, radius * .01f);
            previewCamera.farClipPlane = radius * 12f;
            go.transform.position = bounds.center + new Vector3(1f, .6f, -2f).normalized * radius * 5f;
            go.transform.LookAt(bounds.center);
            var data = previewCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.volumeLayerMask = 0;
            AddLight(stage.transform, bounds.center, new Vector3(-1, 1, -2), radius, 12f, Color.white);
            AddLight(stage.transform, bounds.center, new Vector3(1, .3f, -1), radius, 6f, new Color(.5f, 1f, .9f));
            texture = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
            texture.name = "SCRAP · " + item.inventoryModel.name;
            texture.Create();
            previewCamera.targetTexture = texture;
            previewCamera.Render();
            previewCamera.targetTexture = null;
            textures.Add(item.inventoryModel, texture);
            return texture;
        }
        catch
        {
            if (texture) { texture.Release(); Destroy(texture); }
            throw;
        }
        finally
        {
            stage.SetActive(false); Destroy(stage);
            // Offscreen Camera.Render can invalidate existing Canvas batches in URP.
            // This runs only for a newly cached model, never for a cached thumbnail.
            foreach(var graphic in FindObjectsByType<UnityEngine.UI.Graphic>())graphic.SetAllDirty();
        }
    }

    private static void AddLight(Transform parent, Vector3 center, Vector3 offset, float radius, float intensity, Color color)
    {
        var go = new GameObject("Luz de objeto", typeof(Light));
        go.transform.SetParent(parent, false);
        go.transform.position = center + offset.normalized * radius * 3f;
        go.transform.LookAt(center);
        var light = go.GetComponent<Light>();
        light.type = LightType.Spot;
        light.spotAngle = 65f;
        light.range = radius * 10f;
        light.intensity = intensity;
        light.color = color;
        light.shadows = LightShadows.None;
        light.cullingMask = 1 << Layer;
        light.renderingLayerMask = (int)Lighting;
        go.AddComponent<UniversalAdditionalLightData>().renderingLayers = (RenderingLayerMask)Lighting;
    }

    private void OnDestroy()
    {
        foreach (var texture in textures.Values)
            if (texture) { texture.Release(); Destroy(texture); }
        textures.Clear();
    }
}
