using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// GPU check: the same glyphs must remain visible, be partially clipped, then vanish behind a solid wall.
public static class VerifyWorldTextOcclusion
{
    public static object Main()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save scene changes first.");
        var setup=EditorSceneManager.GetSceneManagerSetup();var reports=new List<object>();
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Depth test camera").AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=1.5f;camera.aspect=2;
            camera.transform.position=new Vector3(0,0,-10);camera.nearClipPlane=.1f;camera.farClipPlane=30;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Temporary opaque occluder";
            var wallMat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));wallMat.SetColor("_BaseColor",Color.black);wall.GetComponent<Renderer>().sharedMaterial=wallMat;
            var mats=AssetDatabase.FindAssets("t:Material",new[]{"Assets/EnvironmentUpgrade/WorldText/Materials"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            foreach(var path in mats)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);GameObject label;
                Renderer renderer;
                if(material.shader.name=="SCRAP/WorldTextDepth")
                {
                    label=new GameObject("Bitmap label");var text=label.AddComponent<TextMesh>();
                    text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text="VISIBLE";text.fontSize=64;text.characterSize=.2f;
                    text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=Color.white;
                    text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);
                    renderer=label.GetComponent<Renderer>();renderer.sharedMaterial=material;
                }
                else
                {
                    label=new GameObject("SDF label");var text=label.AddComponent<TextMeshPro>();
                    var fontPath=material.shader.name.Contains("Mobile")?"Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset":"Assets/Fonts/ZillaSlab-Medium SDF.asset";
                    text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);text.fontSharedMaterial=material;
                    text.text="VISIBLE";text.fontSize=12;text.color=Color.white;text.alignment=TextAlignmentOptions.Center;
                    text.rectTransform.sizeDelta=new Vector2(10,3);text.ForceMeshUpdate(true);renderer=text.renderer;
                }
                // Fit the exact mesh so font metrics do not affect the assertion.
                var bounds=renderer.bounds;camera.transform.position=new Vector3(bounds.center.x,bounds.center.y,-10);
                camera.orthographicSize=Mathf.Max(.3f,Mathf.Max(bounds.size.y*.8f,bounds.size.x*.38f));
                wall.SetActive(false);int visible=Pixels(camera);
                float halfWidth=camera.orthographicSize*camera.aspect;
                wall.transform.position=new Vector3(camera.transform.position.x+halfWidth,camera.transform.position.y,-2);
                wall.transform.localScale=new Vector3(halfWidth*2,camera.orthographicSize*4,.2f);wall.SetActive(true);
                int partial=Pixels(camera);
                wall.transform.position=new Vector3(camera.transform.position.x,camera.transform.position.y,-2);
                wall.transform.localScale=new Vector3(halfWidth*4,camera.orthographicSize*4,.2f);
                int hidden=Pixels(camera);
                bool pass=visible>30&&partial>0&&partial<visible*.8f&&hidden<visible*.01f;
                reports.Add(new{material=path,shader=material.shader.name,visiblePixels=visible,partiallyCoveredPixels=partial,fullyCoveredPixels=hidden,pass});
                UnityEngine.Object.DestroyImmediate(label);
                if(!pass)throw new InvalidOperationException("Occlusion failed for "+path+": "+visible+" / "+partial+" / "+hidden);
            }
            UnityEngine.Object.DestroyImmediate(wallMat);
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        System.IO.File.WriteAllText("Temp/world-text-occlusion-test.json",Newtonsoft.Json.JsonConvert.SerializeObject(reports,Newtonsoft.Json.Formatting.Indented));
        return reports;
    }
    static int Pixels(Camera camera)
    {
        var rt=RenderTexture.GetTemporary(768,384,24,RenderTextureFormat.ARGB32);
        var old=camera.targetTexture;var active=RenderTexture.active;var texture=new Texture2D(768,384,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            texture.ReadPixels(new Rect(0,0,768,384),0,0);texture.Apply();
            return texture.GetPixels32().Count(p=>p.r>100&&p.g>100&&p.b>100);
        }
        finally{camera.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(texture);RenderTexture.ReleaseTemporary(rt);}
    }
}
