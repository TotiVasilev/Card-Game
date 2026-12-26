using System;
using UnityEngine;
using UnityEngine.UI;

// One card of a summon as a real thing in space, with a thickness and two sides.
public class SummonCard : MonoBehaviour {
    const float Scale = .01f, Thickness = 9;
    const int Layers = 7;

    public Summoned Result { get; private set; }
    // The rank its light shows. The best cards sometimes pretend to be less at first.
    public Rarity Light { get; set; }
    public bool Revealed { get; set; }
    public bool Busy { get; set; }
    // Where it belongs, and how far it is lifted toward the player.
    public Vector3 Home { get; set; }
    public Quaternion HomeTurn { get; set; } = Quaternion.identity;
    public Vector3 Seat { get; set; }
    public Quaternion SeatTurn { get; set; } = Quaternion.identity;
    public float Lift { get; set; }
    // Half a turn is 180. From 180 (face down) to 0.
    public float Turn { get; set; } = 180;
    public float Size { get; set; } = 1;
    public float Trembling { get; set; }
    public Vector2 Lean { get; set; }
    public bool Hovered { get; set; }
    public SummonStage.Light2 Halo { get; private set; }

    SummonStage stage;
    Transform turner;
    CardMotion motion;
    CardLights lights;
    readonly Image[] layers = new Image[Layers];
    CanvasGroup note, face;
    Image outline;
    RectTransform tagRect;
    Vector2 lean;
    float glow, lift, tagShown, dimmed;
    public float GlowBoost { get; set; }
    public bool Dimmed { get; set; }
    // In front of all other cards.
    public bool OnTop { set => canvas.sortingOrder = value ? 30 : 2 + order; }
    Canvas canvas;
    int order;

    public static SummonCard Create(SummonStage stage, Summoned result, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace, int order, bool many) {
        var root = SummonStage.Group("Card " + result.Card.CardName, stage.World);
        var card = root.gameObject.AddComponent<SummonCard>();
        card.stage = stage;
        card.order = order;
        card.Result = result;
        card.Light = result.Rarity;
        card.Halo = stage.AddLight("Halo", root, SummonStage.Style.Halo, 5.4f, false, 1);
        card.Halo.transform.localPosition = new Vector3(0, 0, .5f);
        card.turner = SummonStage.Group("Turner", root);

        var canvas = card.canvas = new GameObject("Canvas", typeof(RectTransform)).AddComponent<Canvas>();
        canvas.transform.SetParent(card.turner, false);
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 2 + order;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
        var rect = (RectTransform)canvas.transform;
        rect.sizeDelta = new Vector2(190, 310);
        rect.localScale = Vector3.one * Scale;
        rect.gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3;

        // The edge of the card: its outline several times, one behind the other.
        for (int i = 0; i < Layers; i++) card.layers[i] = ScreenLook.Add(rect, "Edge", null, Vector2.zero, new Vector2(190, 310));

        GameObject front;
        if (result.Card is ChampionData { isTroop: false } champion) {
            var view = Instantiate(championPrefab, rect);
            // At its best. Holding it later shows all forms.
            view.ShowForm(champion, 2);
            front = view.gameObject;
        } else front = makeFace(result.Card, rect);
        // Several cards at once are too small to read.
        if (many && front.TryGetComponent<ClearFace>(out var clear)) clear.Always = true;
        card.motion = front.GetComponent<CardMotion>();
        card.motion.BecomePicture();
        card.motion.back.SetActive(true);
        ((RectTransform)front.transform).anchoredPosition = Vector2.zero;
        front.transform.localScale = Vector3.one;
        card.face = front.AddComponent<CanvasGroup>();
        front.TryGetComponent(out card.lights);
        var back = card.motion.back.GetComponent<Image>();
        for (int i = 0; i < Layers; i++) {
            var layer = card.layers[i];
            layer.sprite = back.sprite;
            layer.type = back.type;
            layer.preserveAspect = back.preserveAspect;
            layer.rectTransform.sizeDelta = back.rectTransform.rect.size;
            layer.rectTransform.anchoredPosition = back.rectTransform.anchoredPosition;
            layer.rectTransform.localPosition += Vector3.forward * (Thickness * i / (Layers - 1f));
        }
        card.motion.back.transform.localPosition += Vector3.forward * Thickness;
        card.outline = ScreenLook.Add(rect, "Outline", ScreenLook.Get.thinFrame, Vector2.zero, new Vector2(202, 322));
        card.outline.type = Image.Type.Sliced;
        card.outline.color = Color.clear;

        card.BuildTag(rect);
        SummonStage.SetLayer(root);
        card.turner.localRotation = Quaternion.Euler(0, card.Turn, 0);
        card.ShowSide();
        return card;
    }

    void BuildTag(RectTransform rect) {
        var look = ScreenLook.Get;
        var plate = ScreenLook.Add(rect, "Tag", null, new Vector2(0, -181), new Vector2(120, 34));
        tagRect = plate.rectTransform;
        note = plate.gameObject.AddComponent<CanvasGroup>();
        note.alpha = 0;
        if (Result.IsNew) {
            plate.color = new Color(.5f, .3f, .05f, .92f);
            look.Write(plate.transform, "New", 24, new Vector2(0, 1), new Vector2(120, 34), TextAnchor.MiddleCenter, ScreenLook.Cream);
        } else {
            plate.color = new Color(.16f, .08f, .28f, .92f);
            look.Write(plate.transform, "+" + Result.Echoes, 23, new Vector2(14, 1), new Vector2(100, 34), TextAnchor.MiddleCenter, new Color(.92f, .78f, 1));
            ScreenLook.Add(plate.rectTransform, "Echo", look.echo, new Vector2(-32, 0), Vector2.one * 40);
        }
    }

    public void ShowTag() => tagShown = Mathf.Max(tagShown, .001f);

    // Where the middle of the card is on the picture of the stage.
    public Vector3 Middle => turner.position;

    // Where a point of the picture is on the card, from -1 to 1 in both directions.
    public Vector2 PlaceOn(Vector2 onPicture) {
        var ray = stage.RayFrom(onPicture);
        var plane = new Plane(transform.forward, transform.position);
        if (!plane.Raycast(ray, out float far)) return Vector2.one * 9;
        var spot = transform.InverseTransformPoint(ray.GetPoint(far));
        return new Vector2(spot.x / .95f, spot.y / 1.55f);
    }

    // Reaches a little past the edge, so that cards don't slip away from under the pointer when they lean.
    public bool IsUnder(Vector2 onPicture) {
        var spot = PlaceOn(onPicture);
        return Mathf.Abs(spot.x) < 1.07f && Mathf.Abs(spot.y) < 1.05f;
    }

    void ShowSide() {
        var toCamera = stage.Camera.transform.position - turner.position;
        bool front = Vector3.Dot(turner.forward, toCamera) < 0;
        if (motion.front.activeSelf == front && motion.back.activeSelf == !front) return;
        motion.front.SetActive(front);
        motion.back.SetActive(!front);
    }

    void LateUpdate() {
        float dt = Mathf.Min(Time.deltaTime, .05f), soft = 1 - Mathf.Exp(-11 * dt);
        lift = Mathf.Lerp(lift, Lift + (Hovered && !Busy ? .7f : 0), soft);
        lean = Vector2.Lerp(lean, Hovered && !Busy ? Lean : Vector2.zero, soft);
        var place = Seat + Vector3.back * lift;
        place.y += Mathf.Sin(Time.time * 1.3f + Seat.x * .8f + Seat.y) * .035f;
        transform.position = stage.World.position + place + (Vector3)(UnityEngine.Random.insideUnitCircle * (Trembling * .07f));
        transform.localRotation = SeatTurn;
        turner.localRotation = Quaternion.Euler(-lean.y * 17, Turn + lean.x * 21, 0);
        turner.localScale = Vector3.one * Size;
        ShowSide();
        if (lights) lights.InPlay = Revealed;
        // A turned card under the pointer gets a thin outline: it can be held to see more of it.
        var line = outline.color;
        outline.color = new Color(1, .84f, .5f, Mathf.MoveTowards(line.a, Hovered && Revealed && !Busy ? .95f : 0, dt * 7));

        var color = SummonLook.Get.Of(Light);
        float strength = Light switch { Rarity.Common => .16f, Rarity.Rare => .42f, Rarity.SuperRare => .62f, _ => .95f };
        glow = Mathf.Lerp(glow, (strength * (1 + .22f * Mathf.Sin(Time.time * 2.4f + Seat.x)) + (Hovered ? .3f : 0)) * (Dimmed ? .15f : 1), soft);
        Halo.Color = color;
        Halo.Amount = glow + GlowBoost;
        dimmed = Mathf.MoveTowards(dimmed, Dimmed ? 1 : 0, dt * 4);
        face.alpha = 1 - .72f * dimmed;
        var edge = Color.Lerp(Color.Lerp(SummonStage.Bright(color), Color.black, .45f), Color.black, dimmed * .7f);
        for (int i = 0; i < Layers; i++) layers[i].color = edge;

        if (tagShown > 0 && tagShown < 1) {
            tagShown = Mathf.Min(1, tagShown + dt * 4);
            float t = tagShown - 1, bounce = 1 + t * t * (2.7f * t + 1.7f);
            note.alpha = tagShown;
            tagRect.localScale = Vector3.one * bounce;
        }
    }

    void OnDestroy() { if (stage) stage.Remove(Halo); }
}
