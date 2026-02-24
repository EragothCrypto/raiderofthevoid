using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor menu to set a test score for ship unlock testing.
/// </summary>
public static class SetTestScore
{
    private const string HighScoreKey = "RaiderOfTheVoid_HighScore";
    private const string TotalScoreKey = "RaiderOfTheVoid_TotalScore";
    private const int TestScore = 100000;

    [MenuItem("Raider of the Void/Set Test Score 100k")]
    public static void SetTestScore100k()
    {
        PlayerPrefs.SetInt(HighScoreKey, TestScore);
        PlayerPrefs.SetInt(TotalScoreKey, TestScore);
        PlayerPrefs.Save();
        Debug.Log($"Set High Score and Total Score to {TestScore:N0}. You can now test ship switching in Settings.");
    }
}
