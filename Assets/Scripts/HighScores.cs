using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Best runs (asteroids destroyed), saved between sessions with PlayerPrefs.
/// </summary>
public static class HighScores
{
    public const int Count = 5;
    const string KeyPrefix = "HighScore";

    // best first
    public static List<int> Load()
    {
        var scores = new List<int>();
        for (int i = 0; i < Count; i++)
        {
            int score = PlayerPrefs.GetInt(KeyPrefix + i, 0);
            if (score > 0) scores.Add(score);
        }
        return scores;
    }

    public static void Add(int score)
    {
        if (score <= 0) return;

        var scores = Load();
        scores.Add(score);
        scores.Sort((a, b) => b.CompareTo(a));

        for (int i = 0; i < Count && i < scores.Count; i++)
            PlayerPrefs.SetInt(KeyPrefix + i, scores[i]);
        PlayerPrefs.Save();
    }
}
