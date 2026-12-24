using UnityEngine;

// What the player has chosen on the options screen. It is remembered for the next time the game is started.
public static class GameOptions {
    static readonly string[] PaceNames = { "Slow", "Normal", "Fast" };
    static readonly float[] Paces = { 1.6f, 1, .5f };

    public static bool Fullscreen {
        get => PlayerPrefs.GetInt("Fullscreen", 1) == 1;
        set {
            PlayerPrefs.SetInt("Fullscreen", value ? 1 : 0);
            Screen.fullScreen = value;
        }
    }

    public static bool ScreenShake {
        get => PlayerPrefs.GetInt("Screen shake", 1) == 1;
        set => PlayerPrefs.SetInt("Screen shake", value ? 1 : 0);
    }

    static int Pace {
        get => Mathf.Clamp(PlayerPrefs.GetInt("Opponent pace", 1), 0, Paces.Length - 1);
        set => PlayerPrefs.SetInt("Opponent pace", value);
    }

    // The pauses of the opponent are this many times as long as usual.
    public static float OpponentPace => Paces[Pace];
    public static string OpponentPaceName => PaceNames[Pace];
    public static void NextOpponentPace() => Pace = (Pace + 1) % Paces.Length;
}
