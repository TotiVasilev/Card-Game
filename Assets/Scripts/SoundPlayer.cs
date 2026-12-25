using System.Collections.Generic;
using UnityEngine;

// Plays the music and the sounds of the SoundBank. It creates itself when something is played for the first time.
public class SoundPlayer : MonoBehaviour {
    // Seconds in which one piece of music turns into the next.
    const float Blend = 2.5f;
    // The same sound again within this time would only be louder.
    const float Pause = .045f;
    const int Voices = 20;

    // A piece of music that is playing. It fades out once it is not the current one.
    class Turntable {
        public AudioSource source;
        public float volume, shown;
    }

    static SoundPlayer player;
    static SoundPlayer Get {
        get {
            if (!player) player = new GameObject("Sound").AddComponent<SoundPlayer>();
            return player;
        }
    }

    readonly AudioSource[] voices = new AudioSource[Voices];
    readonly Turntable[] tables = { new Turntable(), new Turntable() };
    readonly Dictionary<Sound, float> lastTimes = new Dictionary<Sound, float>();
    readonly Dictionary<Sound, int> lastClips = new Dictionary<Sound, int>();
    SoundBank.Track[] playlist;
    int nextVoice, currentTable, currentTrack = -1;
    AudioSource held;
    float quietUntil, hush = 1, heldVolume;
    int heldAt;

    void Awake() {
        for (int i = 0; i < Voices; i++) voices[i] = AddSource();
        foreach (var table in tables) table.source = AddSource();
        held = AddSource();
    }

    AudioSource AddSource() {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    // ---------- Sounds ----------

    public static void Play(Sound sound, float volume = 1, float delay = 0, float pitch = 1) {
        // Nothing can be heard while the game is being closed or edited.
        if (Application.isPlaying) Get.PlayNow(sound, volume, delay, pitch);
    }

    void PlayNow(Sound sound, float volume, float delay, float pitch) {
        var effect = SoundBank.Get ? SoundBank.Get.Find(sound) : null;
        if (effect == null || effect.clips.Length == 0) return;
        volume *= effect.volume * Loudness(GameOptions.SoundVolume);
        float time = Time.unscaledTime + delay;
        if (volume <= 0 || lastTimes.TryGetValue(sound, out float last) && Mathf.Abs(time - last) < Pause) return;
        lastTimes[sound] = time;

        int count = effect.clips.Length, pick = Random.Range(0, count);
        if (count > 1 && lastClips.TryGetValue(sound, out int before) && pick == before) pick = (pick + 1) % count;
        lastClips[sound] = pick;

        var voice = FreeVoice();
        voice.clip = effect.clips[pick];
        voice.volume = volume;
        voice.pitch = pitch * (1 + Random.Range(-effect.variation, effect.variation));
        if (delay > 0) voice.PlayDelayed(delay); else voice.Play();
    }

    // A sound that goes on for as long as this is called in every frame, for example while something is charging.
    public static void Hold(Sound sound, float volume, float pitch) { if (Application.isPlaying) Get.HoldNow(sound, volume, pitch); }

    void HoldNow(Sound sound, float volume, float pitch) {
        var effect = SoundBank.Get ? SoundBank.Get.Find(sound) : null;
        if (effect == null || effect.clips.Length == 0) return;
        if (held.clip != effect.clips[0] || !held.isPlaying) {
            held.clip = effect.clips[0];
            held.loop = true;
            held.volume = 0;
            held.Play();
        }
        heldVolume = volume * effect.volume * Loudness(GameOptions.SoundVolume);
        held.pitch = pitch;
        heldAt = Time.frameCount;
    }

    // The next one that is silent. If there is none, the oldest sound has to stop.
    AudioSource FreeVoice() {
        for (int i = 0; i < Voices; i++) {
            nextVoice = (nextVoice + 1) % Voices;
            if (!voices[nextVoice].isPlaying) break;
        }
        return voices[nextVoice];
    }

    // The ear hears half the strength as much more than half as loud.
    static float Loudness(float setting) => setting * setting;

    // ---------- Music ----------

    public static void PlayMenuMusic() => Get.Change(SoundBank.Get ? SoundBank.Get.menuMusic : null);
    public static void PlayMatchMusic() => Get.Change(SoundBank.Get ? SoundBank.Get.matchMusic : null);

    // Turns the music down for a while, so that something else can be heard.
    public static void Hush(float seconds) => Get.quietUntil = Time.unscaledTime + seconds;

    void Change(SoundBank.Track[] list) {
        if (list == playlist) return;
        playlist = list;
        currentTrack = -1;
        NextTrack();
    }

    void NextTrack() {
        if (playlist == null || playlist.Length == 0) return;
        // Any piece but the one that was just heard.
        currentTrack = currentTrack < 0 ? Random.Range(0, playlist.Length)
            : (currentTrack + Random.Range(1, Mathf.Max(2, playlist.Length))) % playlist.Length;
        currentTable = 1 - currentTable;
        var table = tables[currentTable];
        table.source.clip = playlist[currentTrack].clip;
        table.source.time = 0;
        table.source.volume = table.shown = 0;
        table.volume = playlist[currentTrack].volume;
        table.source.Play();
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f), master = Loudness(GameOptions.MusicVolume);
        if (held.isPlaying) {
            bool wanted = Time.frameCount - heldAt < 3;
            held.volume = Mathf.MoveTowards(held.volume, wanted ? heldVolume : 0, dt * (wanted ? 3 : 5));
            if (!wanted && held.volume <= 0) held.Stop();
        }
        hush = Mathf.MoveTowards(hush, Time.unscaledTime < quietUntil ? .22f : 1, dt * 1.6f);
        for (int i = 0; i < tables.Length; i++) {
            var table = tables[i];
            if (!table.source.isPlaying) continue;
            table.shown = Mathf.MoveTowards(table.shown, i == currentTable ? 1 : 0, dt / Blend);
            table.source.volume = table.shown * table.volume * master * hush;
            if (i != currentTable && table.shown <= 0) table.source.Stop();
        }
        var playing = tables[currentTable].source;
        // Also goes on when a piece has stopped by itself, for example while the computer was asleep.
        if (playlist != null && playlist.Length > 0 && (!playing.isPlaying || playing.clip.length - playing.time < Blend)) NextTrack();
    }
}
