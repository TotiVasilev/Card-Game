using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// The summoning gate, a small world of its own far below the table: five rings of metal that turn around a crystal,
// under a night sky. Its camera paints on a picture that the summon page shows.
public class SummonStage : MonoBehaviour {
    // A layer no other camera cares about, and a place that is too far away for them.
    public const int Layer = 31;
    static readonly Vector3 Place = new Vector3(0, -6000, 0);
    public const int Sockets = 10;
    const float SocketRadius = 4.93f;

    class Wheel {
        public Transform transform;
        public Material material;
        public Vector3 axis;
        public float speed, tumble, turned, tumbled;
        // How far it has turned to face the player, and the moment it locks in place.
        public float aligned, lockedAt = -10;
    }

    class Socket {
        public Transform transform;
        public Material gem;
        public Light2 light;
    }

    // A flat light that always looks at the camera.
    public class Light2 {
        public Transform transform;
        public Material material;
        public Color Color { set => material.SetColor(Tint, value); }
        public float Amount { set => material.SetFloat(AmountId, value); }
        public float Size { set => transform.localScale = Vector3.one * value; }
    }

    static readonly int Tint = Shader.PropertyToID("_Tint"), StyleId = Shader.PropertyToID("_Style"), AmountId = Shader.PropertyToID("_Amount"), Clock = Shader.PropertyToID("_Clock"),
        Seed = Shader.PropertyToID("_Seed"), DepthId = Shader.PropertyToID("_Depth"), Glow = Shader.PropertyToID("_Glow"), Power = Shader.PropertyToID("_Power"), Core = Shader.PropertyToID("_Core"),
        ColorA = Shader.PropertyToID("_ColorA"), ColorB = Shader.PropertyToID("_ColorB"), Energy = Shader.PropertyToID("_Energy"), Dark = Shader.PropertyToID("_Dark"), Marks = Shader.PropertyToID("_Marks");
    public enum Style { Dot, Halo, Ring, Rays, Beam, Tunnel, Trail, Star, Crack }

    public Camera Camera { get; private set; }
    public RenderTexture Picture { get; private set; }

    // ---------- What the show changes ----------

    // The light of the whole gate, and what it turns into.
    public Color Mood { get; set; }
    Color mood;
    // How awake the gate is, from 0 to 1, and how far its rings have turned to face the player.
    public float Charge { get; set; }
    public float Align { get; set; }
    public float Energy01 { get; set; }
    public float Darkness { get; set; }
    // 1 while the gate can be seen, 0 when it has burst.
    public bool GateVisible { set { gate.gameObject.SetActive(value); } }
    public float CorePower { get; set; } = .5f;
    public float CoreSize { get; set; } = 1;
    public Vector3 EyePlace { get; set; }
    public Vector3 EyeTarget { get; set; }
    public float EyeWidth { get; set; } = 40;
    // The camera glides instead of jumping. 0 means that it is there at once.
    public float Glide { get; set; } = 3;
    public float Shaking { get; set; }
    // The camera leans a little to where the pointer is, which shows the depth. From -1 to 1.
    public Vector2 Leaning { get; set; }
    Vector2 leaning;
    public Transform World => transform;

    SummonLook look;
    Transform gate;
    readonly List<Wheel> wheels = new List<Wheel>();
    readonly List<Socket> sockets = new List<Socket>();
    readonly List<Material> clocked = new List<Material>();
    readonly List<Light2> lights = new List<Light2>();
    readonly Dictionary<Style, Material> plain = new Dictionary<Style, Material>();
    Material sky, core;
    Transform coreGem, tunnel;
    Light2 coreHalo, coreRays, coreStar;
    Material tunnelMaterial;
    ParticleSystem dust, sparks, streaks;
    Volume volume;
    Bloom bloom;
    ChromaticAberration fringe;
    LensDistortion bulge;
    ColorAdjustments grade;
    Vignette vignette;
    Vector3 eye, target;
    float width, shake, flash, clock;

    public static SummonStage Create() {
        var stage = new GameObject("Summon stage").AddComponent<SummonStage>();
        stage.transform.position = Place;
        stage.look = SummonLook.Get;
        stage.Build();
        SetLayer(stage.transform);
        return stage;
    }

    public static void SetLayer(Transform root) { foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = Layer; }

    // ---------- Building ----------

    void Build() {
        Mood = mood = look.gate;
        Camera = new GameObject("Eye").AddComponent<Camera>();
        Camera.transform.SetParent(transform, false);
        Camera.cullingMask = 1 << Layer;
        Camera.clearFlags = CameraClearFlags.SolidColor;
        Camera.backgroundColor = Color.black;
        Camera.nearClipPlane = .1f;
        Camera.farClipPlane = 400;
        Camera.allowHDR = true;
        var data = Camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        data.volumeLayerMask = 1 << Layer;
        data.renderShadows = false;

        volume = new GameObject("Effects").AddComponent<Volume>();
        volume.transform.SetParent(transform, false);
        volume.isGlobal = true;
        volume.priority = 10;
        // Asking for the profile makes a copy, so that the file stays as it is.
        volume.sharedProfile = look.camera;
        volume.profile.TryGet(out bloom);
        volume.profile.TryGet(out fringe);
        volume.profile.TryGet(out bulge);
        volume.profile.TryGet(out grade);
        volume.profile.TryGet(out vignette);

        sky = Copy(look.sky);
        Solid("Sky", transform, SummonShapes.Ball, sky).localScale = Vector3.one * 180;

        gate = Group("Gate", transform);
        AddWheel(4.55f, 5.3f, .34f, 3, 0, new Vector3(0, 0, 1), 5, 0);
        AddWheel(3.72f, 4.3f, .26f, 1, 120, new Vector3(1, .35f, 0), -9, 17);
        AddWheel(2.92f, 3.5f, .24f, 2, 0, new Vector3(-.4f, 1, 0), 13, -23);
        AddWheel(2.28f, 2.66f, .2f, 1, 60, new Vector3(.8f, -.6f, 0), -19, 31);
        AddWheel(1.6f, 2.04f, .18f, 1, 0, new Vector3(.2f, 1, .3f), 27, -41);

        // One socket for every card of a large summon, on the outermost ring.
        var outer = wheels[0].transform;
        for (int i = 0; i < Sockets; i++) {
            float angle = Mathf.PI / 2 - i * Mathf.PI * 2 / Sockets;
            var socket = new Socket { gem = Copy(look.gem) };
            socket.transform = Solid("Socket", outer, SummonShapes.Gem(6, .52f, .26f, .16f), socket.gem);
            socket.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * SocketRadius + Vector3.back * .22f;
            socket.transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg - 90);
            socket.light = AddLight("Socket light", outer, Style.Halo, 2.4f);
            socket.light.transform.localPosition = socket.transform.localPosition + Vector3.back * .4f;
            sockets.Add(socket);
        }

        coreRays = AddLight("Rays", gate, Style.Rays, 17);
        coreRays.transform.localPosition = new Vector3(0, 0, 3);
        coreHalo = AddLight("Halo", gate, Style.Halo, 7);
        coreHalo.transform.localPosition = new Vector3(0, 0, .8f);
        core = Copy(look.gem);
        coreGem = Solid("Core", gate, SummonShapes.Gem(7, 1.35f, .74f, .34f), core);
        coreStar = AddLight("Star", gate, Style.Star, 6);
        coreStar.transform.localPosition = new Vector3(0, 0, -1.6f);

        // Broken stones that float around the gate.
        var random = new System.Random(7);
        float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
        for (int i = 0; i < 26; i++) {
            float angle = R(0, Mathf.PI * 2), far = R(6.4f, 13);
            var stone = Solid("Stone", gate, SummonShapes.Gem(5, R(.3f, 1), R(.1f, .3f), R(.02f, .2f)), i % 3 == 0 ? SharedStone : SharedRock);
            stone.localPosition = new Vector3(Mathf.Cos(angle) * far, Mathf.Sin(angle) * far * .8f, R(-1, 9));
            stone.localRotation = Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360));
            stone.gameObject.AddComponent<Drifting>().Set(R(-9, 9), R(.1f, .35f), R(0, 9));
        }

        tunnelMaterial = Copy(look.glow);
        tunnelMaterial.SetFloat(StyleId, (int)Style.Tunnel);
        clocked.Add(tunnelMaterial);
        tunnel = Solid("Tunnel", transform, SummonShapes.Tube, tunnelMaterial);
        tunnel.gameObject.SetActive(false);

        dust = Swarm("Dust", 260, 9, .035f, .11f);
        var spread = dust.shape;
        spread.shapeType = ParticleSystemShapeType.Box;
        spread.scale = new Vector3(26, 15, 16);
        var drift = dust.noise;
        drift.enabled = true;
        drift.strength = .25f;
        drift.frequency = .3f;
        dust.Play();

        // Light that is drawn to the core while the gate is charging.
        sparks = Swarm("Sparks", 0, .75f, .05f, .16f);
        var ring = sparks.shape;
        ring.shapeType = ParticleSystemShapeType.Donut;
        ring.radius = 7.5f;
        ring.donutRadius = 1.6f;
        var inward = sparks.velocityOverLifetime;
        inward.enabled = true;
        inward.radial = -9.5f;
        inward.orbitalZ = 1.4f;
        Stretch(sparks, .06f);
        sparks.Play();
    }

    Material sharedStone, sharedRock;
    Material SharedStone => sharedStone ? sharedStone : sharedStone = Copy(look.gem);
    Material SharedRock {
        get {
            if (!sharedRock) { sharedRock = Copy(look.metal); sharedRock.SetFloat(Marks, 1); }
            return sharedRock;
        }
    }

    Material Copy(Material original) {
        var copy = new Material(original);
        copies.Add(copy);
        return copy;
    }
    readonly List<Material> copies = new List<Material>();

    public static Transform Group(string name, Transform parent) {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.gameObject.layer = Layer;
        return group;
    }

    public Transform Solid(string name, Transform parent, Mesh mesh, Material material) {
        var solid = Group(name, parent);
        solid.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = solid.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return solid;
    }

    void AddWheel(float inner, float outer, float depth, float repeat, float marks, Vector3 axis, float speed, float tumble) {
        var wheel = new Wheel { axis = axis.normalized, speed = speed, tumble = tumble, material = Copy(look.metal) };
        wheel.material.SetFloat(Marks, marks);
        clocked.Add(wheel.material);
        wheel.transform = Solid("Ring", gate, SummonShapes.Ring(inner, outer, depth, repeat), wheel.material);
        wheels.Add(wheel);
    }

    // A light that faces the camera. OnTop shines through everything in front of it.
    public Light2 AddLight(string name, Transform parent, Style style, float size, bool onTop = false, int order = 0) {
        var light = new Light2 { material = Copy(look.glow) };
        light.material.SetFloat(StyleId, (int)style);
        light.material.SetFloat(Seed, Random.Range(0f, 50f));
        if (onTop) light.material.SetFloat(DepthId, (int)CompareFunction.Always);
        light.transform = Solid(name, parent, SummonShapes.Quad, light.material);
        light.transform.GetComponent<MeshRenderer>().sortingOrder = order;
        light.Size = size;
        clocked.Add(light.material);
        lights.Add(light);
        return light;
    }

    public void Remove(Light2 light) {
        lights.Remove(light);
        clocked.Remove(light.material);
        copies.Remove(light.material);
        if (light.transform) Destroy(light.transform.gameObject);
        Destroy(light.material);
    }

    // The same material for every swarm of a style. The particles bring the colors.
    public Material Plain(Style style) {
        if (plain.TryGetValue(style, out var material)) return material;
        material = plain[style] = Copy(look.glow);
        material.SetFloat(StyleId, (int)style);
        return material;
    }

    public ParticleSystem Swarm(string name, float perSecond, float life, float small, float large, Transform parent = null) {
        var swarm = Group(name, parent ? parent : transform).gameObject.AddComponent<ParticleSystem>();
        swarm.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = swarm.main;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life);
        main.startSize = new ParticleSystem.MinMaxCurve(small, large);
        main.startSpeed = 0;
        main.maxParticles = 4000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = swarm.emission;
        emission.rateOverTime = perSecond;
        var fade = swarm.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .18f), new GradientAlphaKey(.8f, .6f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var renderer = swarm.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Plain(Style.Dot);
        renderer.sortingOrder = 1;
        return swarm;
    }

    public static void Stretch(ParticleSystem swarm, float length) {
        var renderer = swarm.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = length;
        renderer.lengthScale = 1;
    }

    // Sparks that fly apart from one point.
    public void Burst(Vector3 point, Color color, int count, float speed, float life = 1.1f, float size = .16f, float gravity = .5f) {
        if (!streaks) {
            streaks = Swarm("Burst", 0, 1, .05f, .1f);
            Stretch(streaks, .035f);
            var slow = streaks.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.limit = .6f;
            slow.dampen = .07f;
            streaks.Play();
        }
        var main = streaks.main;
        main.gravityModifier = gravity * .2f;
        for (int i = 0; i < count; i++) {
            var way = Random.onUnitSphere;
            way.z *= .6f;
            streaks.Emit(new ParticleSystem.EmitParams {
                position = point + way * .1f, velocity = way * speed * Mathf.Lerp(.2f, 1, Random.value * Random.value + .1f), startLifetime = life * Random.Range(.45f, 1),
                startSize = size * Random.Range(.4f, 1), startColor = Color.Lerp(Bright(color), Color.white, Random.value * .5f)
            }, 1);
        }
    }

    // The same color with full strength, for places that can't be brighter than white.
    public static Color Bright(Color color) {
        float most = Mathf.Max(color.r, color.g, color.b, .001f);
        return new Color(color.r / most, color.g / most, color.b / most);
    }

    // ---------- Moments ----------

    public Vector3 SocketPlace(int index) => sockets[index].transform.position;

    readonly float[] socketLight = new float[Sockets];
    readonly Color[] socketColor = new Color[Sockets];
    public void LightSocket(int index, Color color) { socketLight[index] = 1.7f; socketColor[index] = color; }
    public void ClearSockets() { for (int i = 0; i < Sockets; i++) { socketLight[i] = 0; socketColor[i] = Mood; } }

    public int Wheels => wheels.Count;
    // Turns a ring to face the player at once, with a clang.
    public void Lock(int index) {
        wheels[index].lockedAt = clock;
        Shaking = Mathf.Max(Shaking, .25f + .1f * index);
    }
    public void Unlock() { foreach (var wheel in wheels) { wheel.lockedAt = -10; wheel.aligned = 0; } }
    public bool IsLocked(int index) => wheels[index].lockedAt >= 0;

    // White light over everything, that fades by itself. Whoever turned the shaking off gets less of it.
    public void Flash(float strength) => flash = Mathf.Max(flash, strength * (GameOptions.ScreenShake ? 1 : .3f));
    float fringing, bulging;
    public void Warp(float amount) { fringing = Mathf.Max(fringing, amount); bulging = Mathf.Max(bulging, amount); }

    public bool TunnelVisible { set => tunnel.gameObject.SetActive(value); }
    public void SetTunnel(Color color, float amount, float speed) {
        tunnelMaterial.SetColor(Tint, color);
        tunnelMaterial.SetFloat(AmountId, amount);
        tunnel.localScale = new Vector3(5.5f, 5.5f, 150);
        tunnel.position = Camera.transform.position + Vector3.back * 6;
        tunnel.Rotate(0, 0, speed * 12 * Time.deltaTime);
    }

    // Puts the camera where it should be, without the way there.
    public void Jump() {
        eye = EyePlace;
        target = EyeTarget;
        width = EyeWidth;
    }

    // Back to how the summon page shows it.
    public void Rest(Color color) {
        Mood = color;
        Charge = Align = Energy01 = Darkness = 0;
        CorePower = .5f;
        CoreSize = 1;
        GateVisible = true;
        TunnelVisible = false;
        ClearSockets();
        Unlock();
        Glide = 2.5f;
        EyePlace = new Vector3(-2.6f, .9f, -16.6f);
        EyeTarget = new Vector3(-3.6f, -.1f, 0);
        EyeWidth = 40;
    }

    // ---------- Every frame ----------

    void OnEnable() { if (Camera) Camera.enabled = true; }
    void OnDisable() { if (Camera) Camera.enabled = false; }

    // Computers that can't keep up get a smaller picture, step by step, until it moves smoothly. All others keep every pixel.
    static readonly float[] Sharpness = { 1, .8f, .64f, .5f };
    const float SlowFrame = 1 / 36f;
    static int sharpness;
    float watched;
    int frames, slow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => sharpness = 0;

    public static float SharpnessNow => Sharpness[sharpness];

    public void Watch(float seconds) {
        // A single long wait, like a window that was dragged, says nothing.
        if (seconds > .5f) return;
        watched += seconds;
        frames++;
        if (seconds > SlowFrame) slow++;
        if (watched < 1.2f) return;
        if (slow > frames * .7f && sharpness < Sharpness.Length - 1) sharpness++;
        watched = 0;
        frames = slow = 0;
    }

    void FitPicture() {
        if (Application.isBatchMode && Picture) return;
        if (Application.isFocused) Watch(Time.unscaledDeltaTime);
        int wide = Mathf.Max(64, Mathf.RoundToInt(Screen.width * SharpnessNow)), high = Mathf.Max(64, Mathf.RoundToInt(Screen.height * SharpnessNow));
        if (Picture && Picture.width == wide && Picture.height == high) return;
        SetPicture(wide, high);
    }

    public void SetPicture(int wide, int high) {
        var old = Picture;
        Picture = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Summon stage", useMipMap = false };
        Picture.Create();
        Camera.targetTexture = Picture;
        if (old) { old.Release(); Destroy(old); }
    }

    void LateUpdate() {
        FitPicture();
        float dt = Mathf.Min(Time.deltaTime, .05f);
        clock += dt * (1 + 1.5f * Energy01);
        mood = Color.Lerp(mood, Mood, 1 - Mathf.Exp(-5 * dt));
        foreach (var material in clocked) if (material) material.SetFloat(Clock, clock);

        sky.SetFloat(Clock, clock);
        var dim = Bright(mood);
        sky.SetColor(ColorB, dim * .8f);
        sky.SetColor(ColorA, Color.Lerp(new Color(.1f, .2f, .5f), dim * .45f, .3f + .4f * Energy01));
        sky.SetFloat(Energy, Energy01);
        sky.SetFloat(Dark, Darkness);

        // Rings: they tumble freely, turn faster with the charge, and stay in one plane once they are locked.
        float fast = 1 + 16 * Charge * Charge;
        for (int i = 0; i < wheels.Count; i++) {
            var wheel = wheels[i];
            bool locked = wheel.lockedAt >= 0;
            wheel.aligned = Mathf.MoveTowards(wheel.aligned, locked ? 1 : 0, dt * (locked ? 7 : 2));
            float hold = Mathf.Max(wheel.aligned * wheel.aligned * (3 - 2 * wheel.aligned), Align);
            wheel.turned += wheel.speed * dt * Mathf.Lerp(fast, 1 + 26 * Charge * Charge, hold);
            wheel.tumbled += wheel.tumble * dt * (1 + 7 * Charge) * (1 - hold);
            var free = Quaternion.AngleAxis(wheel.tumbled, wheel.axis) * Quaternion.AngleAxis(Mathf.Sin(clock * .3f + i) * 24 * (i == 0 ? .25f : 1), Vector3.Cross(wheel.axis, Vector3.forward).sqrMagnitude > .01f ? Vector3.Cross(wheel.axis, Vector3.forward) : Vector3.up);
            wheel.transform.localRotation = Quaternion.Slerp(free, Quaternion.identity, hold) * Quaternion.AngleAxis(wheel.turned, Vector3.forward);
            float since = locked ? Mathf.Exp(-(clock - wheel.lockedAt) * 3.5f) : 0;
            wheel.material.SetColor(Glow, mood);
            wheel.material.SetFloat(Power, .32f + 1.1f * Charge + 2.4f * since);
            wheel.material.SetFloat(Core, (.55f + 1.1f * CorePower) * CoreSize);
        }

        for (int i = 0; i < sockets.Count; i++) {
            float lit = socketLight[i];
            socketLight[i] = lit > 0 ? Mathf.Max(.8f, lit - dt * 1.6f) : 0;
            var color = Color.Lerp(socketColor[i], mood, Charge * .8f);
            sockets[i].gem.SetColor(Glow, lit > 0 ? color : mood * .5f);
            sockets[i].gem.SetFloat(Power, lit > 0 ? lit * (.4f + .35f * Charge) : .06f);
            sockets[i].light.Color = color;
            sockets[i].light.Amount = lit * .5f * (1 + .6f * Charge);
        }

        coreGem.localRotation = Quaternion.Euler(0, clock * 34, 9 * Mathf.Sin(clock * .7f));
        float beat = 1 + .025f * Mathf.Sin(clock * 2.6f) + Charge * .06f * Mathf.Sin(clock * 21);
        coreGem.localScale = Vector3.one * (CoreSize * beat);
        core.SetColor(Glow, mood);
        core.SetFloat(Power, CorePower + Charge * 1.5f);
        SharedStone.SetColor(Glow, mood);
        SharedStone.SetFloat(Power, .12f + .6f * Charge);
        SharedRock.SetColor(Glow, mood);
        SharedRock.SetFloat(Power, 0);
        SharedRock.SetFloat(Core, .5f + CorePower + Charge);
        coreHalo.Color = mood;
        coreHalo.Amount = (.32f + .3f * CorePower + 1.1f * Charge) * CoreSize;
        coreHalo.Size = 6 + 5 * Charge;
        coreRays.Color = mood;
        coreRays.Amount = (.22f + 1.5f * Charge) * CoreSize;
        coreRays.Size = 17 + 9 * Charge;
        coreStar.Color = Color.Lerp(mood, Color.white, .5f);
        coreStar.Amount = (.12f + .9f * Charge) * CoreSize;
        coreStar.Size = 5 + 7 * Charge;

        var flying = dust.main;
        flying.startColor = Color.Lerp(Bright(mood), Color.white, .3f);
        var pulled = sparks.main;
        pulled.startColor = Color.Lerp(Bright(mood), Color.white, .35f);
        var rate = sparks.emission;
        rate.rateOverTime = gate.gameObject.activeSelf ? 420 * Charge : 0;

        // The camera.
        float t = Glide <= 0 ? 1 : 1 - Mathf.Exp(-Glide * dt);
        eye = Vector3.Lerp(eye, EyePlace, t);
        target = Vector3.Lerp(target, EyeTarget, t);
        width = Mathf.Lerp(width, EyeWidth, t);
        leaning = Vector2.Lerp(leaning, Leaning, 1 - Mathf.Exp(-3 * dt));
        shake = Mathf.Max(shake, Shaking);
        Shaking = 0;
        shake = Mathf.MoveTowards(shake, 0, dt * 1.9f);
        float rattle = GameOptions.ScreenShake ? shake * shake : 0;
        var jolt = new Vector3(Mathf.PerlinNoise(clock * 27, 1) - .5f, Mathf.PerlinNoise(clock * 27, 5) - .5f) * (rattle * 1.1f);
        var head = Camera.transform;
        var from = eye + (Vector3)leaning * (eye - target).magnitude * .035f;
        head.localPosition = from + jolt + new Vector3(Mathf.Sin(clock * .23f), Mathf.Cos(clock * .31f)) * .06f;
        head.localRotation = Quaternion.LookRotation(target + jolt * .5f - from, Vector3.up) * Quaternion.Euler(0, 0, (Mathf.PerlinNoise(clock * 22, 9) - .5f) * rattle * 5);
        // Narrow screens see the same width as 16:10 ones.
        Camera.fieldOfView = Camera.aspect >= 1.6f ? width : 2 * Mathf.Atan(Mathf.Tan(width * Mathf.Deg2Rad / 2) * 1.6f / Camera.aspect) * Mathf.Rad2Deg;
        foreach (var light in lights) if (light.transform) light.transform.rotation = head.rotation;

        flash = Mathf.MoveTowards(flash, 0, dt * Mathf.Max(1.2f, flash * 3.2f));
        fringing = Mathf.MoveTowards(fringing, 0, dt * 1.4f);
        bulging = Mathf.MoveTowards(bulging, 0, dt * 1.8f);
        grade.postExposure.value = flash * 2.6f;
        bloom.intensity.value = .75f + .5f * Charge + flash * 1.4f;
        fringe.intensity.value = Mathf.Clamp01(fringing + .12f * Charge);
        bulge.intensity.value = -.45f * bulging;
        vignette.intensity.value = .3f + .14f * Charge;
    }

    // Where a point of the stage is on the picture, from 0 to 1, and the other way around at a distance from the camera.
    public Vector2 OnPicture(Vector3 point) => Camera.WorldToViewportPoint(point);
    public Ray RayFrom(Vector2 onPicture) => Camera.ViewportPointToRay(onPicture);

    void OnDestroy() {
        foreach (var copy in copies) if (copy) Destroy(copy);
        if (volume) Destroy(volume.profile);
        if (Picture) { Picture.Release(); Destroy(Picture); }
    }
}
