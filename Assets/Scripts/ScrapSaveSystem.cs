using System;
using System.IO;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(500)]
public sealed class ScrapSaveSystem : MonoBehaviour
{
    public static ScrapSaveSystem Active {get;private set;}
    public static string TestDirectory;
    public static bool ResumeRequested=true;
    // Keep the destination for the whole session, including Editor assembly reloads.
    [SerializeField, HideInInspector] private string sessionSavePath;
    public static string SavePath=>Active&&!string.IsNullOrEmpty(Active.sessionSavePath)?Active.sessionSavePath:Path.Combine(string.IsNullOrEmpty(TestDirectory)?Application.persistentDataPath:TestDirectory,"SCRAP_Save_v1.json");
    public static bool HasSave=>ReadFile()!=null;
    private bool ready,restoring,dirty;
    private float nextSave;
    public string Status {get;private set;}="";
    public bool IsReady => ready;
    public float LastSavedAt { get; private set; } = float.NegativeInfinity;
    private bool SessionMatchesTestDirectory => string.IsNullOrEmpty(TestDirectory) ||
        !string.IsNullOrEmpty(sessionSavePath) && Path.GetFullPath(sessionSavePath).StartsWith(
            Path.GetFullPath(TestDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
    private ScrapRobotProgression progression;
    private ScrapRobotIntegrity health;
    private void Awake(){Active=this;progression=GetComponent<ScrapRobotProgression>();health=GetComponent<ScrapRobotIntegrity>();progression.Changed+=MarkDirty;health.Died+=SaveAfterDeath;if(!GetComponent<ScrapRobotWorld>())gameObject.AddComponent<ScrapRobotWorld>();}
    public void BeginSession()
    {
        if (ready)
        {
            if (!SessionMatchesTestDirectory) throw new InvalidOperationException("No se puede redirigir una partida real a una sesión de pruebas ya iniciada.");
            return;
        }
        if (string.IsNullOrEmpty(sessionSavePath))
            sessionSavePath = Path.Combine(string.IsNullOrEmpty(TestDirectory) ? Application.persistentDataPath : TestDirectory, "SCRAP_Save_v1.json");
        if (!SessionMatchesTestDirectory) throw new InvalidOperationException("La carpeta de pruebas no coincide con el destino de esta sesión.");
        var data=ResumeRequested?ReadFile():null;
        if(data==null && ScrapHybridWorld.Active)ScrapHybridWorld.Active.Initialize(UnityEngine.Random.Range(1,int.MaxValue),null);
        if (data == null) GetComponent<ScrapRobotWorld>().RegisterAll();
        else
        {
            restoring = true;
            try { Restore(data); }
            finally { restoring = false; }
        }
        ready=true;nextSave=Time.unscaledTime+20;SaveNow();
    }
    private void Update(){if(!ready)return;if(UnityEngine.InputSystem.Keyboard.current!=null&&Application.isFocused&&UnityEngine.InputSystem.Keyboard.current.f5Key.wasPressedThisFrame)SaveNow();else if(dirty||Time.unscaledTime>=nextSave)SaveNow();}
    public void MarkDirty(){if(!restoring&&ready)dirty=true;}
    public static ScrapSaveData ReadFile()
    {
        foreach(var path in new[]{SavePath,SavePath+".bak"})
        {
            try{if(!File.Exists(path))continue;var data=JsonUtility.FromJson<ScrapSaveData>(File.ReadAllText(path));if(data!=null&&data.version==1&&data.progress!=null&&data.progress.inventory!=null&&data.progress.equipped!=null&&data.world!=null&&data.caches!=null)return data;}
            catch(Exception){ }
        }
        return null;
    }
    private void SaveAfterDeath()
    {
        if (ScrapHybridWorld.Active)
        {
            ScrapHybridWorld.Active.RecoveryJob?.ReturnCircuitOnDeath();
            ScrapHybridWorld.Active.WetlandEscape?.DropCore(transform.position);
        }
        SaveNow();
    }

    public void SaveNow()
    {
        if (!ready || restoring || Active != this || string.IsNullOrEmpty(sessionSavePath) || !SessionMatchesTestDirectory) return;
        var modules=GetComponent<ScrapRobotModules>();
        var data=new ScrapSaveData{savedAt=DateTime.UtcNow.ToString("o"),position=transform.position,rotation=transform.rotation,health=health.Current,battery=GetComponent<ScrapBattery>().Energy,dead=health.IsDead,flashlightOwned=modules.Owned,flashlightTested=modules.Tested,progress=progression.ExportProgress()};
        var tutorial=FindAnyObjectByType<ScrapWorkshopTutorial>();if(tutorial){data.tutorialUnlocked=tutorial.Unlocked;data.tutorialOpen=tutorial.IsOpen;}
        if(ScrapHybridWorld.Active){data.worldSeed=ScrapHybridWorld.Active.Seed;data.discoveredSectors=ScrapHybridWorld.Active.ExportDiscovery();
            data.recovery=ScrapHybridWorld.Active.RecoveryJob?.Export();
            data.wetlandEscape=ScrapHybridWorld.Active.WetlandEscape?.Export();
            data.fieldJobs=ScrapHybridWorld.Active.FieldJobs?.Export();
            data.rescueConvoy=ScrapHybridWorld.Active.RescueConvoy?.Export();
            data.trackedMission=ScrapHybridWorld.Active.Missions?.Export();}
        var lockdown=ScrapWorkshopStory.AssemblyLockdown;if(lockdown)data.assemblyResolved=lockdown.Resolved;
        var activeSeal = ScrapAssemblyLockdown.ActiveSeal;
        if (activeSeal && activeSeal.IsSealed) data.lockdownScene = activeSeal.gameObject.scene.name;
        if(ScrapWorkshopStory.Active)data.story=ScrapWorkshopStory.Active.ExportState();
        foreach(var id in FindObjectsByType<ScrapPersistentId>(FindObjectsInactive.Include))
        {
            if(string.IsNullOrEmpty(id.id)||!id.gameObject.scene.IsValid())continue;
            var entry=new ScrapSaveData.Entity{id=id.id,active=id.gameObject.activeSelf,position=id.transform.position};
            var enemy=id.GetComponent<ScrapEnemyVitality>();if(enemy)entry.hp=enemy.Current;
            id.GetComponent<ScrapRobotLifecycle>()?.Write(entry);
            var gate=id.GetComponent<ScrapEnergyGate>();if(gate)entry.opened=gate.Opened;
            data.world.Add(entry);
        }
        foreach(var cache in ScrapLostLoot.Active)
        {
            if(!cache||cache.Quantity<=0)continue;
            var entry=new ScrapSaveData.Cache{position=cache.transform.position,reward=cache.IsReward,sourceId=cache.SourceId};
            foreach(var stack in cache.Contents)if(stack.item&&stack.count>0)entry.items.Add(new ScrapSaveData.Item{id=stack.item.id,count=stack.count});
            data.caches.Add(entry);
        }
        try
        {
            string destination = sessionSavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var temp = destination + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(destination)) File.Replace(temp, destination, destination + ".bak");
            else File.Move(temp, destination);
            Status="PARTIDA GUARDADA";LastSavedAt=Time.unscaledTime;dirty=false;nextSave=Time.unscaledTime+20;
        }
        catch(Exception ex){Status="NO SE PUDO GUARDAR";Debug.LogWarning("SCRAP: fallo al guardar: "+ex.Message);dirty=false;nextSave=Time.unscaledTime+20;}
    }
    private void Restore(ScrapSaveData data)
    {
        if (ScrapHybridWorld.Active)
        {
            ScrapHybridWorld.Active.Initialize(data.worldSeed, data.discoveredSectors);
            ScrapHybridWorld.Active.RecoveryJob?.Restore(data.recovery);
            ScrapHybridWorld.Active.WetlandEscape?.Restore(data.wetlandEscape);
            ScrapHybridWorld.Active.FieldJobs?.Restore(data.fieldJobs);
            ScrapHybridWorld.Active.RescueConvoy?.Restore(data.rescueConvoy);
            ScrapHybridWorld.Active.Missions?.Restore(data);
        }
        GetComponent<ScrapRobotWorld>().RegisterAll();
        progression.ImportProgress(data.progress);
        GetComponent<ScrapRobotModules>().RestoreTutorial(data.flashlightOwned,data.flashlightTested);
        var tutorial=FindAnyObjectByType<ScrapWorkshopTutorial>();if(tutorial)tutorial.RestoreState(data.tutorialUnlocked,data.tutorialOpen);
        var lockdown=ScrapWorkshopStory.AssemblyLockdown;if(lockdown&&data.assemblyResolved)lockdown.ResolvePuzzle();
        foreach(var id in FindObjectsByType<ScrapPersistentId>(FindObjectsInactive.Include))
        {
            var entry=data.world.FirstOrDefault(e=>e.id==id.id);if(entry==null)continue;
            var life = id.GetComponent<ScrapRobotLifecycle>();
            if (life) life.Read(entry);
            else
            {
                var enemy = id.GetComponent<ScrapEnemyVitality>();
                if (enemy) enemy.Restore(entry.hp, entry.active);
            }
            var gate=id.GetComponent<ScrapEnergyGate>();if(gate)gate.RestoreOpened(entry.opened);
            if(id.GetComponent<ScrapUpgradePickup>())id.gameObject.SetActive(entry.active);
            var crate=id.GetComponent<ScrapPushCrate>();if(crate)crate.RestorePosition(entry.position);
        }
        foreach(var cache in ScrapLostLoot.Active.ToArray())if(cache){cache.gameObject.SetActive(false);Destroy(cache.gameObject);}
        foreach(var entry in data.caches)
        {
            var loot=new System.Collections.Generic.List<ScrapRobotProgression.Stack>();
            foreach(var item in entry.items){var asset=progression.Catalog.FirstOrDefault(a=>a&&a.id==item.id);if(asset&&item.count>0)loot.Add(new ScrapRobotProgression.Stack{item=asset,count=item.count});}
            if(loot.Count==0||!health.LootPrefab)continue;
            var cache=Instantiate(health.LootPrefab,entry.position,Quaternion.identity);cache.IsReward=entry.reward;cache.SourceId=entry.sourceId;cache.Initialize(loot);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cache.gameObject,gameObject.scene);
        }
        if(ScrapWorkshopStory.Active)
        {
            ScrapWorkshopStory.Active.RestoreState(data.story);
            ScrapWorkshopStory.Active.RestoreResolvedGates();
        }
        // Older saves can hide a collected module even though it is no longer
        // owned or recoverable in a loot cache. Make that unique module available again.
        foreach(var pickup in FindObjectsByType<ScrapUpgradePickup>(FindObjectsInactive.Include))
        {
            if(!pickup.item||pickup.item.kind!=ScrapItemKind.Ability||pickup.gameObject.activeSelf)continue;
            var id=pickup.GetComponent<ScrapPersistentId>();
            var entry=id?data.world.FirstOrDefault(e=>e.id==id.id):null;
            if(entry==null||entry.active||progression.Owns(pickup.item.ability))continue;
            bool recoverable=data.caches.Any(c=>c.items.Any(i=>i.id==pickup.item.id&&i.count>0));
            if(!recoverable)pickup.gameObject.SetActive(true);
        }
        if(!data.dead&&data.health>0&&data.battery>0)
        {
            GetComponent<ScrapFirstPersonPlayer>().ResetAfterReboot(data.position,data.rotation);
            health.RestoreIntegrity(data.health);GetComponent<ScrapBattery>().RestoreEnergy(data.battery);
            ScrapAssemblyLockdown.RestoreAfterLoad(data.lockdownScene, data.position);
        }
        else
        {
            health.RestoreIntegrity(health.Maximum);GetComponent<ScrapBattery>().RestoreFull();
            foreach(var gate in FindObjectsByType<ScrapAssemblyLockdown>())gate.ResetAfterPlayerReboot();
        }
    }
    private void OnApplicationPause(bool paused){if(paused)SaveNow();}
    private void OnApplicationQuit()=>SaveNow();
    private void OnDestroy(){progression.Changed-=MarkDirty;health.Died-=SaveAfterDeath;if(Active==this)Active=null;}
}
