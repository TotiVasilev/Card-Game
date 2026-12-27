using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Video;

// A painting made of many layers that are moved, turned and faded in every frame. All cards that show it share one
// picture. The files are in "Resources/Living Pictures" in a folder with the name of the film: pages with all layers,
// and a list of what to draw in each frame. Films with too many large layers are a video instead. They are only in memory
// while the film is needed.
public class LivingFilm {
    // The films were made for this many pictures per second.
    const float Speed = 30;
    // The picture is larger than the layers, so that layers which turn or grow stay sharp.
    const int Scale = 2;
    const int KeepUnused = 2;

    struct Piece { public int page; public Rect uv; public float width, height; }
    // The matrix goes from the pixels of the piece to those of the painting, measured from the top left corner.
    struct Layer { public int piece; public bool adds; public float alpha, a, b, c, d, e, f; }
    struct Frame { public int ticks; public Layer[] layers; }

    static readonly Dictionary<string, LivingFilm> films = new Dictionary<string, LivingFilm>();
    static readonly int Film = Shader.PropertyToID("_Film"), Converted = Shader.PropertyToID("_Converted");
    static Material brush;

    readonly string name;
    readonly List<ResourceRequest> loading = new List<ResourceRequest>();
    Texture2D[] pages;
    Piece[] pieces;
    Frame[] frames;
    int width, height, users, current, tickedAt = -1;
    float clock, unusedSince;
    RenderTexture screen;
    VideoPlayer video;
    long shown = -1;

    public Material Material { get; private set; }
    public bool Ready { get; private set; }

    LivingFilm(string name) { this.name = name; }

    // Nothing is left over from the last time the game was started in the editor.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => films.Clear();

    // Whoever borrows a film calls Tick in every frame, and Return in the end.
    public static LivingFilm Borrow(string name) {
        if (!films.TryGetValue(name, out var film)) {
            films[name] = film = new LivingFilm(name);
            film.Load();
        }
        // It starts from the beginning when nobody was watching.
        if (film.users++ == 0) {
            if (film.Ready && Time.unscaledTime - film.unusedSince > .5f) film.Rewind();
            if (film.video) film.video.Play();
        }
        return film;
    }

    public void Return() {
        if (--users > 0) return;
        unusedSince = Time.unscaledTime;
        if (video) {
            video.Pause();
            if (!Ready) Unload();
        }
        // Some were given back before they had finished loading.
        foreach (var film in films.Values) if (film.users <= 0 && !film.Ready && !film.video && film.loading.TrueForAll(l => l.isDone)) film.FinishLoading();
        foreach (var film in films.Values.Where(f => f.users <= 0 && f.Ready).OrderByDescending(f => f.unusedSince).Skip(KeepUnused).ToList()) film.Unload();
    }

    void Load() {
        string folder = "Living Pictures/" + name + "/" + name;
        if (Resources.Load<VideoClip>(folder) is { } clip) { LoadVideo(clip); return; }
        using (var file = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(folder).bytes))) {
            width = file.ReadUInt16();
            height = file.ReadUInt16();
            pages = new Texture2D[file.ReadUInt16()];
            pieces = new Piece[file.ReadUInt16()];
            for (int i = 0; i < pieces.Length; i++)
                pieces[i] = new Piece { page = file.ReadUInt16(), uv = new Rect(file.ReadUInt16(), file.ReadUInt16(), file.ReadUInt16(), file.ReadUInt16()) };
            frames = new Frame[file.ReadUInt16()];
            for (int i = 0; i < frames.Length; i++) {
                frames[i].ticks = file.ReadByte();
                frames[i].layers = new Layer[file.ReadByte()];
                for (int k = 0; k < frames[i].layers.Length; k++)
                    frames[i].layers[k] = new Layer {
                        piece = file.ReadUInt16(), adds = file.ReadByte() > 0, alpha = file.ReadSingle(),
                        a = file.ReadSingle(), b = file.ReadSingle(), c = file.ReadSingle(), d = file.ReadSingle(), e = file.ReadSingle(), f = file.ReadSingle()
                    };
            }
        }
        for (int i = 0; i < pages.Length; i++) loading.Add(Resources.LoadAsync<Texture2D>(folder + " " + (i + 1)));
    }

    // A video that can't be played never gets ready, so the painting just stays.
    void LoadVideo(VideoClip clip) {
        width = (int)clip.width;
        height = (int)clip.height;
        MakeScreen(1, RenderTextureReadWrite.sRGB, false);
        Material.SetFloat(Converted, 1);
        var player = new GameObject("Film " + name);
        Object.DontDestroyOnLoad(player);
        video = player.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.clip = clip;
        video.isLooping = true;
        video.audioOutputMode = VideoAudioOutputMode.None;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = screen;
        video.Play();
    }

    void TickVideo() {
        if (video.frame < 0 || video.frame == shown) return;
        shown = video.frame;
        screen.GenerateMips();
        Ready = true;
    }

    void MakeScreen(int scale, RenderTextureReadWrite colors, bool mips) {
        screen = new RenderTexture(width * scale, height * scale, 0, RenderTextureFormat.ARGB32, colors) {
            name = name, useMipMap = true, autoGenerateMips = mips, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
        };
        Material = new Material(Resources.Load<Material>("Living Picture")) { name = name };
        Material.SetTexture(Film, screen);
    }

    void Unload() {
        films.Remove(name);
        Ready = false;
        if (video) {
            Resources.UnloadAsset(video.clip);
            Object.Destroy(video.gameObject);
        } else if (pages != null) foreach (var page in pages) if (page) Resources.UnloadAsset(page);
        // When the game closes, the video or the screen may already be gone.
        if (screen) {
            screen.Release();
            Object.Destroy(screen);
        }
        Object.Destroy(Material);
    }

    void FinishLoading() {
        for (int i = 0; i < pages.Length; i++) pages[i] = (Texture2D)loading[i].asset;
        loading.Clear();
        // The places on the pages are in pixels from the top left corner until now.
        for (int i = 0; i < pieces.Length; i++) {
            var place = pieces[i].uv;
            float w = pages[pieces[i].page].width, h = pages[pieces[i].page].height;
            pieces[i].width = place.width;
            pieces[i].height = place.height;
            pieces[i].uv = new Rect(place.x / w, 1 - place.y / h, place.width / w, -place.height / h);
        }
        // Layers are mixed in the colors of the files, without any conversion, exactly as they were painted.
        MakeScreen(Scale, RenderTextureReadWrite.Linear, true);
        Rewind();
        Ready = true;
    }

    void Rewind() {
        if (video) { video.frame = 0; return; }
        clock = 0;
        current = 0;
        Draw();
    }

    public void Tick() {
        if (tickedAt == Time.frameCount) return;
        tickedAt = Time.frameCount;
        if (video) { TickVideo(); return; }
        if (!Ready) {
            if (loading.TrueForAll(l => l.isDone)) FinishLoading();
            return;
        }
        clock += Mathf.Min(Time.deltaTime, .1f) * Speed;
        int before = current;
        while (clock >= frames[current].ticks) {
            clock -= frames[current].ticks;
            current = (current + 1) % frames.Length;
        }
        if (current != before || !screen.IsCreated()) Draw();
    }

    void Draw() {
        // A copy, because the pages it is given would be saved in the file by the editor.
        if (!brush) brush = new Material(Resources.Load<Material>("Living Layer"));
        var before = RenderTexture.active;
        Graphics.SetRenderTarget(screen);
        GL.Clear(false, true, Color.black);
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, width, height, 0);
        int page = -1;
        foreach (var layer in frames[current].layers) {
            var piece = pieces[layer.piece];
            if (piece.page != page) {
                if (page >= 0) GL.End();
                page = piece.page;
                brush.mainTexture = pages[page];
                brush.SetPass(0);
                GL.Begin(GL.QUADS);
            }
            GL.MultiTexCoord2(1, layer.alpha, layer.adds ? 1 : 0);
            Corner(layer, piece, 0, 0);
            Corner(layer, piece, 1, 0);
            Corner(layer, piece, 1, 1);
            Corner(layer, piece, 0, 1);
        }
        if (page >= 0) GL.End();
        GL.PopMatrix();
        RenderTexture.active = before;
    }

    static void Corner(in Layer layer, in Piece piece, int right, int down) {
        float x = right * piece.width, y = down * piece.height;
        GL.MultiTexCoord2(0, piece.uv.x + right * piece.uv.width, piece.uv.y + down * piece.uv.height);
        GL.Vertex3(layer.a * x + layer.c * y + layer.e, layer.b * x + layer.d * y + layer.f, 0);
    }
}
