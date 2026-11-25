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
    }
    [Serializable] public sealed class Cache
    {
        public Vector3 position;
        public bool reward;
        public List<Item> items=new List<Item>();
    }
}
