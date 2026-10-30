using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TMPro;

public static class FixWorldTextOcclusion
{
    const string Folder="Assets/EnvironmentUpgrade/WorldText";
    public static object Main()
    {
        if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new InvalidOperationException("Stop Play before editing texts.");
        if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save current scene changes first.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if(!AssetDatabase.IsValidFolder(Folder+"/Materials"))AssetDatabase.CreateFolder(Folder,"Materials");
        var bitmap=Shader.Find("SCRAP/WorldTextDepth");
        var mobile=Shader.Find("SCRAP/TextMeshPro/Mobile Depth");
        var full=Shader.Find("SCRAP/TextMeshPro/Distance Field Depth");
        if(!bitmap||!mobile||!full)throw new InvalidOperationException("Depth-tested text shaders have not imported.");
        var setup=EditorSceneManager.GetSceneManagerSetup();var report=new List<object>();
        try
        {
            foreach(var entry in EditorBuildSettings.scenes.Where(e=>e.enabled&&(e.path.Contains("Zone0")||e.path.EndsWith("Exterior_Fabrica.unity"))))
            {
                var scene=EditorSceneManager.OpenScene(entry.path);
                int legacy=0,tmp=0,screenUI=0;
                foreach(var root in scene.GetRootGameObjects())
                {
                    foreach(var text in root.GetComponentsInChildren<TextMesh>(true))
                    {
                        var renderer=text.GetComponent<Renderer>();if(!renderer||!text.font)continue;
                        var source=text.font.material;
                        string key=Hash128.Compute(AssetDatabase.GetAssetPath(text.font)+text.font.name).ToString().Substring(0,12);
                        string path=Folder+"/Materials/Bitmap_"+key+".mat";
                        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(!mat){mat=new Material(bitmap);AssetDatabase.CreateAsset(mat,path);}
                        mat.mainTexture=source.mainTexture;mat.renderQueue=(int)RenderQueue.Transparent;
                        EditorUtility.SetDirty(mat);renderer.sharedMaterial=mat;legacy++;
                    }
                    foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        var canvas=text.GetComponentInParent<Canvas>();
                        if(canvas&&canvas.rootCanvas.renderMode!=RenderMode.WorldSpace){screenUI++;continue;}
                        var source=text.fontSharedMaterial;if(!source)continue;
                        if(source.shader==mobile||source.shader==full){tmp++;continue;}
                        bool useFull=source.shader.name=="TextMeshPro/Distance Field";
                        if(source.shader.name!="TextMeshPro/Mobile/Distance Field"&&!useFull)
                            throw new InvalidOperationException("Unexpected world-text shader: "+source.shader.name);
                        string key=Hash128.Compute(AssetDatabase.GetAssetPath(source)+source.name).ToString().Substring(0,12);
                        string path=Folder+"/Materials/SDF_"+key+".mat";
                        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(!mat){mat=new Material(source);AssetDatabase.CreateAsset(mat,path);}
                        mat.shader=useFull?full:mobile;mat.renderQueue=(int)RenderQueue.Transparent;
                        EditorUtility.SetDirty(mat);text.fontSharedMaterial=mat;text.ForceMeshUpdate(true);tmp++;
                    }
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                report.Add(new{scene=entry.path,depthTestedTextMesh=legacy,depthTestedTMP=tmp,screenUIUntouched=screenUI});
            }
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        return report;
    }
}
