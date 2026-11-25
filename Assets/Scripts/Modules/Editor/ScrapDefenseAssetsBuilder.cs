using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class ScrapDefenseAssetsBuilder
{
    [MenuItem("SCRAP/Desarrollo/Preparar barrera y escudo refractivo")]
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Sal de Play para preparar las defensas.");
        if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Guarda las escenas antes de continuar.");
        Directory.CreateDirectory("Assets/Resources/ScrapDefenses");AssetDatabase.Refresh();
        var shader=Shader.Find("SCRAP/Energy Defense URP");if(!shader)throw new InvalidOperationException("Falta el shader de defensa.");
        Material Mat(string name,int mode,Color tint)
        {
            string path="Assets/Resources/ScrapDefenses/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(shader);mat.SetFloat("_Mode",mode);mat.SetColor("_Tint",tint);AssetDatabase.CreateAsset(mat,path);}
            return mat;
        }
        Mat("Armor",0,new Color(.38f,.8f,1));Mat("Visor",2,new Color(.35f,.75f,1));Mat("Barrier",1,new Color(.7f,.85f,.34f));
        string modelPath="Assets/Resources/ScrapDefenses/Projector.prefab";
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if(!model)
        {
            var metal=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.16f,.2f,.2f)};
            AssetDatabase.CreateAsset(metal,"Assets/Resources/ScrapDefenses/ProjectorMetal.mat");
            var energy=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.2f,.8f,.65f)};
            energy.EnableKeyword("_EMISSION");energy.SetColor("_EmissionColor",new Color(.1f,.8f,.6f));
            AssetDatabase.CreateAsset(energy,"Assets/Resources/ScrapDefenses/ProjectorEnergy.mat");
            var root=new GameObject("Projector de barrera");
            for(int i=0;i<3;i++)
            {
                var block=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(block.GetComponent<Collider>());
                block.transform.SetParent(root.transform,false);block.transform.localPosition=new Vector3((i-1)*.24f,i==1?.15f:.07f,0);
                block.transform.localScale=new Vector3(.2f,i==1?.3f:.14f,.35f);block.GetComponent<Renderer>().sharedMaterial=i==1?energy:metal;
            }
            model=PrefabUtility.SaveAsPrefabAsset(root,modelPath);Object.DestroyImmediate(root);
        }
        string itemPath="Assets/World/RobotUpgrades/Ability_DeployableBarrier.asset";
        var item=AssetDatabase.LoadAssetAtPath<ScrapUpgradeItem>(itemPath);
        if(!item)
        {
            item=ScriptableObject.CreateInstance<ScrapUpgradeItem>();item.id="ability_deployable_barrier";item.displayName="Barrera desplegable";
            item.kind=ScrapItemKind.Ability;item.ability=ScrapAbility.DeployableBarrier;item.rarity=ScrapRarity.Rare;item.inventoryModel=model;
            item.description="Coloca una pared energética de seis paneles sobre suelo plano. Protege de ataques frontales; desde detrás puedes disparar a través. Los paneles se rompen por separado. Consume 12 de batería, dura 14 s y recarga en 24 s. Cada nivel añade 2 s y 10 puntos por panel.";
            AssetDatabase.CreateAsset(item,itemPath);
        }
        foreach(var path in new[]{"Assets/Development/Dev_CombatLab.unity","Assets/Scenes/Zone01_Taller.unity"})
        {
            var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            var robot=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ScrapRobotProgression>(true)).FirstOrDefault();
            if(!robot)throw new InvalidOperationException("Falta el jugador en "+path);
            var serialized=new SerializedObject(robot);var catalog=serialized.FindProperty("catalog");
            bool present=Enumerable.Range(0,catalog.arraySize).Any(i=>catalog.GetArrayElementAtIndex(i).objectReferenceValue==item);
            if(!present){int index=catalog.arraySize;catalog.InsertArrayElementAtIndex(index);catalog.GetArrayElementAtIndex(index).objectReferenceValue=item;serialized.ApplyModifiedPropertiesWithoutUndo();}
            if(path.Contains("Zone01_Taller")&&!scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ScrapUpgradePickup>(true)).Any(p=>p.item==item))
            {
                var anchor=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ScrapUpgradePickup>(true)).FirstOrDefault(p=>p.item&&p.item.kind==ScrapItemKind.Ability&&p.item.ability==ScrapAbility.Shield);
                var pickup=new GameObject("SCRAP · Módulo barrera desplegable");SceneManager.MoveGameObjectToScene(pickup,scene);
                pickup.transform.position=anchor?anchor.transform.position+Vector3.right*1.3f:new Vector3(8,.7f,8);
                pickup.AddComponent<ScrapUpgradePickup>().item=item;pickup.AddComponent<ScrapPersistentId>().id="ability_deployable_barrier_taller_v1";
                Object.Instantiate(model,pickup.transform,false);
                var label=new GameObject("Etiqueta").AddComponent<TextMeshPro>();label.transform.SetParent(pickup.transform,false);label.transform.localPosition=Vector3.up*.65f;
                label.text="BARRERA DESPLEGABLE\n<size=70%>E · RECUPERAR</size>";label.fontSize=1.1f;label.color=item.Tint;label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(3,1);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            if(opened)EditorSceneManager.CloseScene(scene,true);
        }
        AssetDatabase.SaveAssets();
    }
}
