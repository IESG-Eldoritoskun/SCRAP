using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ScrapSaveData
{
    public int version=1;
    public string savedAt;
    public Vector3 position;
    public Quaternion rotation=Quaternion.identity;
    public float health=100,battery=100;
    public bool dead,flashlightOwned,flashlightTested,tutorialUnlocked,tutorialOpen,assemblyResolved;
    public Progress progress=new Progress();
    public List<Entity> world=new List<Entity>();
    public List<Cache> caches=new List<Cache>();
    public Story story;
    public Recovery recovery;
    public WetlandEscape wetlandEscape;
    public FieldJobs fieldJobs;
    public RescueConvoy rescueConvoy;
    [Serializable] public sealed class RescueConvoy
    {
        public int route;
        public float distance, integrity = 100f;
        public bool completed, announcedAmbush;
        public float[] raiderHealth;
    }
    public string trackedMission;
    public string lockdownScene;
    public int worldSeed;
    public List<string> discoveredSectors = new List<string>();
    [Serializable] public sealed class Recovery
    {
        public int route, checkpoint;
        public bool completed, tracking, carrying;
    }
    [Serializable] public sealed class WetlandEscape
    {
        public int phase, defeated;
        public bool tracking, escaped, bypassOpen;
        public Vector3 droppedAt;
    }
    [Serializable] public sealed class FieldJobs
    {
        public int relayMask, scanStage;
        public float scannedSeconds, relaySeconds;
        public bool scanBackupCalled, scanBackupDefeated;
    }
    [Serializable] public sealed class Story
    {
        public int stage;
        public bool introSeen, contactDone, recharged, gateOpened, enemyDefeated, lootRecovered, installAttempted, returnDone;
        public int assemblyCircuits;
        public bool assemblyPowerConfirmed;
        public int recyclingRelays;
        public bool recyclingPumped;
        public bool coreIsolated, coreCoolingLatched, coreRestored;
        public int coreSequenceProgress;
        public string pendingChapter;
        public List<string> records = new List<string>();
    }
    [Serializable] public sealed class Item { public string id; public int count; }
    [Serializable] public sealed class Progress
    {
        public float strength,speed,capacity,efficiency;
        public int failures;
        public int[] levels=new[]{1,1,1,1,1,1,1,1,1,1,1};
        public int[] equipped=Array.Empty<int>();
        public List<Item> inventory=new List<Item>();
    }
    [Serializable] public sealed class Entity
    {
        public string id;
        public bool active=true,opened;
        public Vector3 position;
        public float hp;
        public bool robotStateKnown, respawnPending, civilianDistrust;
        public float respawnRemaining;
    }
    [Serializable] public sealed class Cache
    {
        public Vector3 position;
        public bool reward;
        public string sourceId;
        public List<Item> items=new List<Item>();
    }
}
