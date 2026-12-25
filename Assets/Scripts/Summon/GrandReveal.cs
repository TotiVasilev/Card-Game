using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The big moment of an ultra rare card, over the whole screen: a glimpse of the eyes, the painting that draws itself in
// lines of light, and then the painting itself with the name.
public class GrandReveal : MonoBehaviour {
    // The canvas is this high, like the screens of the menu.
    const float High = 800, Far = 4;
    static readonly int Lines = Shader.PropertyToID("_Lines"), Fill = Shader.PropertyToID("_Fill"), LightId = Shader.PropertyToID("_Light"), CenterId = Shader.PropertyToID("_Center"), Clock = Shader.PropertyToID("_Clock"),
        Tint = Shader.PropertyToID("_Tint"), StyleId = Shader.PropertyToID("_Style"), Amount = Shader.PropertyToID("_Amount");

    public bool Running { get; private set; }
    // The player doesn't want to wait any longer.
    public bool Hurry { get; set; }

    SummonStage stage;
    RectTransform root;
    CanvasGroup group, words;
    Image dark, backdrop, shadeLeft, shadeRight, shadeBelow;
    RawImage painting;
    // The strip with the eyes, and its mirrored continuation to the left and to the right for wide screens.
    readonly RawImage[] eyes = new RawImage[3];
    readonly Image[] slitShades = new Image[2];
    RectTransform slit;
    readonly Image[] slitLines = new Image[2];
    readonly Image[] gems = new Image[4];
    Image rays;
    Material lineArt, slitGlow, raysLight;
    Text title, kind, about;
    RenderTexture canvasPicture;
    Texture still;
    Material moving;
    LivingFilm film;
    float clock;
    Color color;

    float Wide => High * stage.Camera.aspect;

    public static GrandReveal Create(SummonStage stage) {
        var canvas = new GameObject("Grand reveal", typeof(RectTransform)).AddComponent<Canvas>();
        canvas.transform.SetParent(stage.Camera.transform, false);
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        var reveal = canvas.gameObject.AddComponent<GrandReveal>();
        reveal.stage = stage;
        reveal.root = (RectTransform)canvas.transform;
        reveal.gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2;
        reveal.Build();
        SummonStage.SetLayer(canvas.transform);
        canvas.gameObject.SetActive(false);
        return reveal;
    }

    void Build() {
        var look = ScreenLook.Get;
        group = gameObject.AddComponent<CanvasGroup>();
        dark = ScreenLook.Add(root, "Dark", null, Vector2.zero, new Vector2(4000, 1200));
        backdrop = ScreenLook.Add(root, "Backdrop", null, Vector2.zero, Vector2.zero);
        backdrop.material = Resources.Load<Material>("Painting Blur");
        rays = ScreenLook.Add(root, "Rays", null, Vector2.zero, Vector2.one * 2100);
        rays.material = raysLight = new Material(SummonLook.Get.glow);
        raysLight.SetFloat(StyleId, (int)SummonStage.Style.Rays);
        painting = Raw("Painting", root);
        lineArt = new Material(SummonLook.Get.grandReveal);
        painting.material = lineArt;

        shadeBelow = ScreenLook.Add(root, "Shade", look.fade, new Vector2(0, -High / 2 + 150), new Vector2(300, 2400));
        shadeBelow.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
        shadeBelow.color = new Color(.01f, .012f, .03f, .96f);

        slit = ScreenLook.Add(root, "Slit", null, Vector2.zero, Vector2.zero).rectTransform;
        slit.GetComponent<Image>().color = Color.black;
        // A stencil, because the simpler mask can't be slanted.
        slit.gameObject.AddComponent<Mask>();
        slit.localRotation = Quaternion.Euler(0, 0, -5);
        for (int i = 0; i < eyes.Length; i++) eyes[i] = Raw("Eyes", slit);
        for (int i = 0; i < slitShades.Length; i++) {
            slitShades[i] = ScreenLook.Add(slit, "Shade", look.fade, Vector2.zero, Vector2.zero);
            slitShades[i].rectTransform.localScale = new Vector3(1 - 2 * i, 1, 1);
            slitShades[i].color = new Color(0, 0, 0, .9f);
        }
        slitGlow = new Material(SummonLook.Get.glow);
        slitGlow.SetFloat(StyleId, (int)SummonStage.Style.Beam);
        for (int i = 0; i < 2; i++) {
            slitLines[i] = ScreenLook.Add(root, "Line", null, Vector2.zero, new Vector2(16, 2200));
            slitLines[i].material = slitGlow;
            slitLines[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 85);
        }

        words = new GameObject("Words", typeof(RectTransform)).AddComponent<CanvasGroup>();
        words.transform.SetParent(root, false);
        title = look.Write(words.transform, "", 96, new Vector2(0, -232), new Vector2(1240, 120), TextAnchor.MiddleCenter, ScreenLook.Cream);
        title.resizeTextForBestFit = true;
        title.resizeTextMaxSize = 96;
        title.resizeTextMinSize = 40;
        var shadow = title.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .8f);
        shadow.effectDistance = new Vector2(3, -4);
        kind = look.Write(words.transform, "", 25, new Vector2(0, -302), new Vector2(1240, 40), TextAnchor.MiddleCenter, Color.white);
        about = look.Write(words.transform, "", 19, new Vector2(0, -338), new Vector2(1000, 50), TextAnchor.MiddleCenter, new Color(.86f, .86f, .92f));
        for (int i = 0; i < gems.Length; i++) {
            gems[i] = ScreenLook.Add((RectTransform)words.transform, "Gem", look.gem, new Vector2((i - 1.5f) * 40, -166), Vector2.one * 34);
            ScreenLook.Add(gems[i].rectTransform, "Rim", look.gemRim, Vector2.zero, Vector2.one * 38);
        }
    }

    static RawImage Raw(string name, Transform parent) {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        return image;
    }

    // ---------- The living painting ----------

    // The painting with its own effects or its film is drawn on a picture first, so that the lines of light know it.
    void Prepare(Sprite art, Material material, string filmName) {
        still = art.texture;
        moving = material;
        film?.Return();
        film = string.IsNullOrEmpty(filmName) ? null : LivingFilm.Borrow(filmName);
        if (canvasPicture) { canvasPicture.Release(); Destroy(canvasPicture); }
        float most = Mathf.Min(1, 2048f / Mathf.Max(still.width, still.height));
        canvasPicture = new RenderTexture(Mathf.RoundToInt(still.width * most), Mathf.RoundToInt(still.height * most), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) {
            useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
        };
        painting.texture = canvasPicture;
        PaintPicture();
    }

    void PaintPicture() {
        film?.Tick();
        var material = film != null && film.Ready ? film.Material : moving;
        if (!material) { Graphics.Blit(still, canvasPicture); return; }
        var before = RenderTexture.active;
        Graphics.SetRenderTarget(canvasPicture);
        GL.Clear(false, true, Color.black);
        GL.PushMatrix();
        GL.LoadOrtho();
        var texture = material.mainTexture;
        material.mainTexture = still;
        material.SetPass(0);
        GL.Begin(GL.QUADS);
        GL.Color(Color.white);
        for (int i = 0; i < 4; i++) {
            float x = i == 1 || i == 2 ? 1 : 0, y = i > 1 ? 1 : 0;
            GL.TexCoord2(x, y);
            GL.Vertex3(x, y, 0);
        }
        GL.End();
        material.mainTexture = texture;
        GL.PopMatrix();
        RenderTexture.active = before;
    }

    // ---------- The show ----------

    public IEnumerator Play(CardData card, bool wait) {
        Running = true;
        Hurry = false;
        gameObject.SetActive(true);
        var champion = card as ChampionData;
        var item = card as EquipmentData;
        var owner = item ? DeckList.Get.OwnerOf(item) : null;
        var aura = champion ? champion.auraColor : owner ? owner.auraColor : ScreenLook.Gold;
        // Pale auras are hard to see as light, so they get more color, and those without any become gold.
        Color.RGBToHSV(aura, out float hue, out float saturation, out _);
        color = saturation < .08f ? SummonStage.Bright(ScreenLook.Gold) : Color.HSVToRGB(hue, Mathf.Max(saturation, .68f), 1);
        var light = color * 1.5f;
        light.a = 1;

        if (champion) Prepare(champion.finalForm.artwork, champion.finalFormMaterial, champion.livingPicture);
        else Prepare(item.cardArtwork, null, null);
        float ratio = (float)still.width / still.height;
        // Wide enough for the screen or high enough, whichever shows more of the painting.
        float high = ratio > .85f ? High * 1.16f : Mathf.Min(High * 1.75f, Wide * .62f / ratio);
        painting.rectTransform.sizeDelta = new Vector2(high * ratio, high);
        // The upper part of tall paintings matters more.
        float rise = -(high - High) * .5f * (ratio > .85f ? .35f : .72f);
        backdrop.sprite = champion ? champion.finalForm.artwork : item.cardArtwork;
        float cover = Mathf.Max(Wide, High * ratio) * 1.15f;
        backdrop.rectTransform.sizeDelta = new Vector2(cover, cover / ratio);
        lineArt.SetColor(LightId, light);
        lineArt.SetVector(CenterId, new Vector4(.5f, .5f - rise / high, 0, 0));
        slitGlow.SetColor(Tint, light * 1.4f);
        raysLight.SetColor(Tint, light);
        raysLight.SetFloat(Amount, 0);
        rays.rectTransform.anchoredPosition = new Vector2(0, 40);
        stage.Mood = color;

        title.text = champion ? champion.finalForm.displayName : item.displayName;
        kind.text = Rarity.UltraRare.Name() + (champion ? " champion" : " signature item");
        kind.color = Color.Lerp(color, Color.white, .35f);
        about.text = champion ? champion.CardName + "  •  " + champion.faction : "Belongs to " + (owner ? owner.CardName + "  •  " + owner.faction : "nobody");
        foreach (var gem in gems) gem.color = color;

        dark.color = new Color(.004f, .005f, .014f, 0);
        backdrop.color = shadeBelow.color = Color.clear;
        lineArt.SetFloat(Lines, 0);
        lineArt.SetFloat(Fill, 0);
        painting.color = Color.white;
        words.alpha = 0;
        group.alpha = 1;
        SetSlit(0, 0);
        yield return Over(.28f, t => dark.color = new Color(.004f, .005f, .014f, t));

        // The eyes, or a glimpse of the item.
        var glimpse = champion ? champion.baseForm.artwork : item.cardArtwork;
        foreach (var part in eyes) part.texture = glimpse.texture;
        var middle = champion ? new Vector2(champion.face.x, 1 - champion.face.y) : new Vector2(.5f, .5f);
        float share = champion ? champion.faceSize * .62f : .3f;
        const float SlitHigh = 190;
        float seenHigh = share * .8f, seenWide = seenHigh * (Wide * 1.1f / SlitHigh) * glimpse.texture.height / glimpse.texture.width;
        // A face is never stretched: what doesn't fit is shown narrower.
        float slitWide = Wide * 1.1f;
        if (seenWide > 1) { slitWide /= seenWide; seenWide = 1; }
        SoundPlayer.Play(Sound.RevealKnock, 1, 0, .8f);
        stage.Shaking = .35f;
        yield return Over(1.05f, t => {
            float open = Mathf.Min(Mathf.SmoothStep(0, 1, t / .16f), Mathf.SmoothStep(0, 1, (1 - t) / .12f));
            SetSlit(open, SlitHigh);
            slit.sizeDelta = new Vector2(4000, SlitHigh * open);
            var size = new Vector2(slitWide, SlitHigh) * (1.1f + .1f * t);
            var seen = new Rect(Mathf.Clamp(middle.x - seenWide / 2 + (t - .5f) * .03f, 0, 1 - seenWide), Mathf.Clamp(middle.y - share * .02f - seenHigh / 2, 0, 1 - seenHigh), seenWide, seenHigh);
            for (int i = 0; i < eyes.Length; i++) {
                eyes[i].rectTransform.sizeDelta = size;
                eyes[i].rectTransform.anchoredPosition = new Vector2(i == 0 ? 0 : i == 1 ? -size.x : size.x, 0);
                eyes[i].uvRect = i == 0 ? seen : new Rect(seen.xMax, seen.y, -seen.width, seen.height);
            }
            for (int i = 0; i < slitShades.Length; i++) {
                slitShades[i].rectTransform.sizeDelta = new Vector2(Wide * .3f, SlitHigh * 1.4f);
                slitShades[i].rectTransform.anchoredPosition = new Vector2((i * 2 - 1) * Wide * .38f, 0);
            }
        });
        SetSlit(0, 0);

        // The painting in lines of light.
        SoundPlayer.Play(Sound.GrandLines);
        yield return Over(1.45f, t => {
            lineArt.SetFloat(Lines, 1.25f * t * (.35f + .65f * t));
            painting.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.2f, 1.08f, t);
            painting.rectTransform.anchoredPosition = new Vector2(0, rise * Mathf.Lerp(.7f, 1, t));
        });
        yield return Over(.14f, t => painting.color = new Color(1, 1, 1, 1 - .85f * t));
        painting.color = Color.white;

        // And there it is.
        SoundPlayer.Play(Sound.GrandHit);
        stage.Flash(1.15f);
        stage.Warp(1);
        stage.Shaking = 1.15f;
        var center = stage.Camera.transform.position + stage.Camera.transform.forward * 6;
        stage.Burst(center, color, 260, 13, 1.7f, .13f, .4f);
        backdrop.color = Color.Lerp(new Color(.2f, .2f, .26f), color * .4f, .4f) + new Color(0, 0, 0, 1);
        StartCoroutine(ShowWords());
        yield return Over(.85f, t => {
            float fast = 1 - Mathf.Pow(1 - t, 3);
            lineArt.SetFloat(Fill, 1.4f * fast);
            raysLight.SetFloat(Amount, 1.9f - 1.1f * fast);
            painting.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.22f, 1.02f, fast);
            shadeBelow.color = new Color(.01f, .012f, .03f, .96f * fast);
        });
        float until = Time.time + (wait ? 9 : 2.4f), from = Time.time;
        Hurry = false;
        while (Time.time < until && !(Hurry && Time.time > from + .25f)) {
            painting.rectTransform.localScale = Vector3.one * (1.02f + .008f * (Time.time - from));
            yield return null;
        }
        SoundPlayer.Play(Sound.SummonFly, .7f);
        yield return Over(.3f, t => group.alpha = 1 - t, true);
        Running = false;
        film?.Return();
        film = null;
        gameObject.SetActive(false);
    }

    void SetSlit(float open, float high) {
        slit.gameObject.SetActive(open > 0);
        for (int i = 0; i < 2; i++) {
            slitLines[i].gameObject.SetActive(open > 0);
            var up = Quaternion.Euler(0, 0, -5) * Vector2.up;
            slitLines[i].rectTransform.anchoredPosition = up * ((i * 2 - 1) * high / 2 * open);
        }
    }

    IEnumerator ShowWords() {
        yield return new WaitForSeconds(.22f);
        SoundPlayer.Play(Sound.SummonLock, .8f, 0, .8f);
        stage.Shaking = .5f;
        foreach (var gem in gems) gem.rectTransform.localScale = Vector3.zero;
        about.color = new Color(.86f, .86f, .92f, 0);
        for (float t = 0; t < 1; t += Time.deltaTime / .2f) {
            words.alpha = t;
            title.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.1f, 1, 1 - (1 - t) * (1 - t));
            yield return null;
        }
        words.alpha = 1;
        title.rectTransform.localScale = Vector3.one;
        stage.Shaking = .35f;
        for (int i = 0; i < gems.Length; i++) {
            SoundPlayer.Play(Sound.SummonOffer, .6f, 0, 1 + .19f * i);
            for (float t = 0; t < 1; t += Time.deltaTime / .11f) {
                gems[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1, t);
                yield return null;
            }
            gems[i].rectTransform.localScale = Vector3.one;
        }
        for (float t = 0; t < 1; t += Time.deltaTime / .3f) {
            about.color = new Color(.86f, .86f, .92f, t);
            yield return null;
        }
    }

    IEnumerator Over(float seconds, Action<float> show, bool always = false) {
        for (float t = 0; t < 1; t += Time.deltaTime / seconds * (Hurry && !always ? 5 : 1)) {
            show(t);
            yield return null;
        }
        show(1);
    }

    void LateUpdate() {
        clock += Mathf.Min(Time.deltaTime, .05f);
        lineArt.SetFloat(Clock, clock);
        slitGlow.SetFloat(Clock, clock);
        raysLight.SetFloat(Clock, clock);
        PaintPicture();
        // It always fills the picture of the camera, however wide that is looking.
        root.localPosition = Vector3.forward * Far;
        root.localRotation = Quaternion.identity;
        root.localScale = Vector3.one * (2 * Far * Mathf.Tan(stage.Camera.fieldOfView * Mathf.Deg2Rad / 2) / High);
    }

    // Ends at once, for skipping.
    public void Stop() {
        if (!Running) return;
        StopAllCoroutines();
        film?.Return();
        film = null;
        Running = false;
        gameObject.SetActive(false);
    }

    void OnDestroy() {
        film?.Return();
        Destroy(lineArt);
        Destroy(slitGlow);
        Destroy(raysLight);
        if (canvasPicture) { canvasPicture.Release(); Destroy(canvasPicture); }
    }
}
