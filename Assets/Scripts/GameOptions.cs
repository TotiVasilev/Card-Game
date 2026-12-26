using UnityEngine;

// What the player has chosen on the options screen. It is remembered for the next time the game is started.
public static class GameOptions {
    static readonly string[] PaceNames = { "Slow", "Normal", "Fast" };
    static readonly float[] Paces = { 1.6f, 1, .5f };

    public static bool Fullscreen {
        get => PlayerPrefs.GetInt("Fullscreen", 1) == 1;
        set {
            PlayerPrefs.SetInt("Fullscreen", value ? 1 : 0);
            ApplyScreen();
        }
    }

    // Always in the full resolution of the monitor. Without this the game starts in the size it had the last time,
    // and switching to fullscreen would only stretch the picture of the window.
    static void ApplyScreen() {
        if (Phone.On) { ApplyPhone(); return; }
        int width = Display.main.systemWidth, height = Display.main.systemHeight;
        if (Fullscreen) Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(width * 3 / 4, height * 3 / 4, FullScreenMode.Windowed);
    }

#if !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyAtStart() => ApplyScreen();
#endif

    // Only on phones: less to draw, so the battery lasts longer and slow phones keep up.
    public static bool Saver {
        get => PlayerPrefs.GetInt("Battery saver", 0) == 1;
        set {
            PlayerPrefs.SetInt("Battery saver", value ? 1 : 0);
            ApplyPhone();
        }
    }

    static void ApplyPhone() {
        // Phones only draw 30 pictures a second unless they are asked for more.
        Application.targetFrameRate = Saver ? 30 : 60;
        int wide = Mathf.Max(Display.main.systemWidth, Display.main.systemHeight), high = Mathf.Min(Display.main.systemWidth, Display.main.systemHeight);
        // Every point of the screen, unless the player wants to save the battery. Only screens with far more points than an
        // eye can see get fewer.
        float share = Mathf.Min(1, (Saver ? 720f : 1440) / high);
        int width = Mathf.RoundToInt(wide * share), height = Mathf.RoundToInt(high * share);
        if (Screen.width != width || Screen.height != height) Screen.SetResolution(width, height, true);
    }

    public static bool ScreenShake {
        get => PlayerPrefs.GetInt("Screen shake", 1) == 1;
        set => PlayerPrefs.SetInt("Screen shake", value ? 1 : 0);
    }

    // From 0 to 1, in steps of a quarter.
    public static float MusicVolume => VolumeStep("Music") / 4f;
    public static float SoundVolume => VolumeStep("Sounds") / 4f;
    public static void NextMusicVolume() => PlayerPrefs.SetInt("Music", (VolumeStep("Music") + 1) % 5);
    public static void NextSoundVolume() => PlayerPrefs.SetInt("Sounds", (VolumeStep("Sounds") + 1) % 5);
    static int VolumeStep(string key) => Mathf.Clamp(PlayerPrefs.GetInt(key, 3), 0, 4);

    static int Pace {
        get => Mathf.Clamp(PlayerPrefs.GetInt("Opponent pace", 1), 0, Paces.Length - 1);
        set => PlayerPrefs.SetInt("Opponent pace", value);
    }

    // The pauses of the opponent are this many times as long as usual.
    public static float OpponentPace => Paces[Pace];
    public static string OpponentPaceName => PaceNames[Pace];
    public static void NextOpponentPace() => Pace = (Pace + 1) % Paces.Length;
}
