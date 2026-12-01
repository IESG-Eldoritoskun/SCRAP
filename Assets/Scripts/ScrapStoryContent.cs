using System;
using UnityEngine;

public static class ScrapStoryContent
{
    [Serializable] public sealed class Line
    {
        public string speaker, text, illustration;
        public float voicePitch = 1f;
    }
    [Serializable] public sealed class Conversation { public string id, title; public Line[] lines; }
    [Serializable] public sealed class Record { public string id, code, title, author, body; }
    [Serializable] public sealed class Catalog { public Conversation[] conversations; public Record[] records; }
    private static Catalog catalog;
    public static Catalog Data => catalog ?? (catalog = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("ScrapStory/Workshop").text));
    public static Conversation Dialogue(string id) => Array.Find(Data.conversations, x => x.id == id);
    public static Record Terminal(string id) => Array.Find(Data.records, x => x.id == id);
}
