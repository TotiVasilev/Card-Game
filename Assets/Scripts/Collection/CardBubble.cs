using System;
using UnityEngine;
using UnityEngine.UI;

// Shows a card larger beside the small one that the pointer rests on. Champions are shown in all three forms with their
// signature item. It never gets in the way of the pointer, so the page under it can still be clicked and scrolled.
public class CardBubble : MonoBehaviour {
    // Moving across the cards doesn't open one after the other.
    const float Delay = .14f, Margin = 10, Header = 48, Footer = 34;

    CardView championPrefab;
    Func<CardData, Transform, GameObject> makeFace;
    CardPreview preview;
    CanvasGroup group;
    RectTransform root, spot;
    CardData card;
    Vector3 spotPlace;
    float rested;

    public CardData Shown { get; private set; }

    // The bubble stays away while the preview shows a card over the whole page.
    public static CardBubble Create(RectTransform page, CardView championPrefab, CardPreview preview, Func<CardData, Transform, GameObject> makeFace) {
        var bubble = new GameObject("Bubble", typeof(RectTransform)).AddComponent<CardBubble>();
        bubble.root = (RectTransform)bubble.transform;
        bubble.root.SetParent(page, false);
        bubble.championPrefab = championPrefab;
        bubble.makeFace = makeFace;
        bubble.preview = preview;
        bubble.group = bubble.gameObject.AddComponent<CanvasGroup>();
        bubble.group.blocksRaycasts = bubble.group.interactable = false;
        bubble.group.alpha = 0;
        return bubble;
    }

    // The pointer came to a small card, or left it.
    public void Point(CardData pointed, RectTransform at) {
        Close();
        card = pointed;
        spot = at;
        spotPlace = at.position;
        rested = 0;
    }

    public void Leave(CardData left) {
        if (left != card) return;
        card = null;
        Close();
    }

    public void Clear() {
        card = null;
        Close();
        group.alpha = 0;
    }

    void Close() => Shown = null;

    void Open() {
        Shown = card;
        foreach (Transform child in root) Destroy(child.gameObject);
        group.alpha = 0;

        // Where the small card is on the page.
        var page = (RectTransform)root.parent;
        var corners = new Vector3[4];
        spot.GetWorldCorners(corners);
        Vector2 low = page.InverseTransformPoint(corners[0]), high = page.InverseTransformPoint(corners[2]), middle = (low + high) / 2;
        var area = page.rect;
        int count = CardPreview.CountOf(card);
        float header = count > 1 ? Header : 10, scale;
        Vector2 size, place;
        if (count > 1) {
            // Several cards go above or below, wherever there is more room.
            float over = area.yMax - high.y, under = low.y - area.yMin, room = Mathf.Max(over, under) - Margin * 2;
            scale = Mathf.Clamp(Mathf.Min((room - header - Footer) / 310, (area.width - Margin * 4) / count / 206), .7f, 1.15f);
            size = new Vector2(count * 206 * scale + 14, 310 * scale + header + Footer);
            place = new Vector2(middle.x, over > under ? high.y + Margin + size.y / 2 : low.y - Margin - size.y / 2);
        } else {
            scale = 1.25f;
            size = new Vector2(Mathf.Max(300, 206 * scale + 14), 310 * scale + header + Footer);
            bool right = area.xMax - high.x > size.x + Margin * 2;
            place = new Vector2(right ? high.x + Margin + size.x / 2 : low.x - Margin - size.x / 2, middle.y);
        }
        var reach = (area.size - size) / 2 - Vector2.one * Margin;
        place = new Vector2(Mathf.Clamp(place.x, area.center.x - reach.x, area.center.x + reach.x), Mathf.Clamp(place.y, area.center.y - reach.y, area.center.y + reach.y));
        root.anchoredPosition = place - area.center;

        var panel = ScreenLook.Add(root, "Panel", null, Vector2.zero, size);
        panel.color = new Color(.02f, .025f, .055f);
        ScreenLook.Get.AddFrame(panel.rectTransform, 3);
        CardPreview.LayOut(card, panel.rectTransform, championPrefab, makeFace, scale, (Footer - header) / 2, 15, 30);
        string about = CardPreview.About(card) + (Collection.Mine.Has(card) ? "" : "  •  <color=#FF9980>Not yours yet</color>");
        var words = ScreenLook.Get.Write(panel.transform, about, 15, new Vector2(0, -size.y / 2 + 18), new Vector2(size.x - 16, 26), TextAnchor.MiddleCenter, new Color(.78f, .78f, .85f));
        words.font = ScreenLook.Get.body;
        root.SetAsLastSibling();
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (card && (!spot || preview.IsOpen)) Clear();
        if (card && (spot.position - spotPlace).magnitude > spot.lossyScale.x) {
            // The page is being scrolled.
            spotPlace = spot.position;
            rested = 0;
            Close();
        }
        if (card && !Shown && (rested += dt) >= Delay) Open();
        group.alpha = Mathf.MoveTowards(group.alpha, Shown ? 1 : 0, dt * 9);
        root.localScale = Vector3.one * Mathf.Lerp(.96f, 1, group.alpha);
        if (!Shown && group.alpha == 0 && root.childCount > 0) foreach (Transform child in root) Destroy(child.gameObject);
    }
}
