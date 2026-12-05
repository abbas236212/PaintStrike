using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Top 5 Free Style scores, saved on this computer with PlayerPrefs (as JSON text).
/// </summary>
public static class Leaderboard
{
    [Serializable] public class Entry { public string name; public int score; public int wave; public string date; }
    [Serializable] class Table { public List<Entry> entries = new List<Entry>(); }

    const string Key = "PS_Leaderboard";
    const int MaxEntries = 5;

    public static List<Entry> Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(json)) return new List<Entry>();
        var t = JsonUtility.FromJson<Table>(json);
        return t != null ? t.entries : new List<Entry>();
    }

    /// Adds a score; returns its rank (1-5) or 0 if it did not make the top 5.
    public static int Add(string name, int score, int wave)
    {
        var list = Load();
        var e = new Entry { name = name, score = score, wave = wave, date = DateTime.Now.ToString("dd MMM") };
        list.Add(e);
        list.Sort((a, b) => b.score.CompareTo(a.score));
        if (list.Count > MaxEntries) list.RemoveRange(MaxEntries, list.Count - MaxEntries);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Table { entries = list }));
        PlayerPrefs.Save();
        int rank = list.IndexOf(e);
        return rank >= 0 ? rank + 1 : 0;
    }

    public static void Clear() { PlayerPrefs.DeleteKey(Key); }
}
