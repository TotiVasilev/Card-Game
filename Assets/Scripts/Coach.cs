using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Explains things to new players: it darkens the screen except for what it talks about, and says something about it in
// a small panel beside that.
public class Coach : MonoBehaviour {
    // The words of one step, and the places it is about.
    public class Step {
        public string Title, Words;
        public RectTransform[] Spots = Array.Empty<RectTransform>();
        // Without this there is a button to go on.
        public Func<bool> Done;
    }

    static float Width => Phone.On ? 540 : 430;
    static readonly Color Quiet = new Color(.84f, .84f, .9f);

    CoachShade shade;
    CanvasGroup group;
    RectTransform panel;
    Text title, words, count;
    MenuButton next, leave;
    Step step;
    bool wantsNext;
    float shown;
    Vector2 place;
    readonly List<RectTransform> live = new List<RectTransform>();
    RectTransform Area => (RectTransform)transform;

    public bool IsBusy => step != null;
    public Step Now => step;

    // Blocks keeps the pointer away from everything behind it. In a match the rules decide what can be done instead.
    public static Coach Create(Transform parent, bool blocks, string leaveWords = null, Action left = null) {
        var coach = new GameObject("Coach", typeof(RectTransform)).AddComponent<Coach>();
        CardChoice.Fill((RectTransform)coach.transform, parent);
        coach.Build(blocks, leaveWords, left);
        return coach;
    }

    void Build(bool blocks, string leaveWords, Action left) {
        var look = ScreenLook.Get;
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        shade = new GameObject("Shade", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<CoachShade>();
        CardChoice.Fill((RectTransform)shade.transform, transform);
        shade.color = new Color(.004f, .006f, .02f, .66f);
        shade.raycastTarget = blocks;

        var face = ScreenLook.Add(Area, "Panel", null, Vector2.zero, new Vector2(Width, 200));
        face.color = new Color(.03f, .035f, .07f);
        face.raycastTarget = true;
        panel = face.rectTransform;
        look.AddFrame(panel, 3);
        look.AddCrest(panel);
        title = look.Write(panel, "", 25, Vector2.zero, new Vector2(Width - 40, 34), TextAnchor.MiddleLeft, ScreenLook.Cream);
        words = look.Write(panel, "", 19, Vector2.zero, new Vector2(Width - 40, 100), TextAnchor.UpperLeft, Quiet);
        words.font = look.body;
        words.lineSpacing = 1.06f;
        next = MenuButton.Create(panel, "Next", new Vector2(130, 42), 19, () => wantsNext = true);
        if (left != null) leave = MenuButton.Create(panel, leaveWords, new Vector2(150, 36), 15, left);
        gameObject.SetActive(false);
    }

    // Shows one step until it is done. Wait for it in a coroutine of something that stays active.
    public IEnumerator Show(Step what, string button = "Next") {
        step = what;
        wantsNext = false;
        gameObject.SetActive(true);
        title.text = what.Title;
        words.text = Phone.Words(what.Words);
        next.Label.text = button;
        bool asks = what.Done == null;
        next.gameObject.SetActive(asks);
        float high = Mathf.Ceil(words.preferredHeight), whole = 64 + high + (asks || leave ? 62 : 20);
        panel.sizeDelta = new Vector2(Width, whole);
        title.rectTransform.anchoredPosition = new Vector2(0, whole / 2 - 34);
        words.rectTransform.sizeDelta = new Vector2(Width - 40, high + 4);
        words.rectTransform.anchoredPosition = new Vector2(0, whole / 2 - 58 - high / 2);
        next.Rect.anchoredPosition = new Vector2(Width / 2 - 84, -whole / 2 + 34);
        if (leave) leave.Rect.anchoredPosition = new Vector2(-Width / 2 + 94, -whole / 2 + 32);
        Aim();
        place = BestPlace();
        panel.anchoredPosition = place;
        while (step == what && !(asks ? wantsNext : what.Done())) yield return null;
        if (step == what) step = null;
    }

    public void Hide() => step = null;

    // As if its button was pressed.
    public void GoOn() => wantsNext = true;

    // Goes away at once.
    public void Stop() {
        step = null;
        shown = group.alpha = 0;
        gameObject.SetActive(false);
    }

    // ---------- Where it is ----------

    // The rectangle around something, in the space of this screen.
    Rect Around(RectTransform thing) {
        var corners = new Vector3[4];
        thing.GetWorldCorners(corners);
        Vector2 low = Vector2.one * float.MaxValue, high = -low;
        foreach (var corner in corners) {
            Vector2 point = transform.InverseTransformPoint(corner);
            low = Vector2.Min(low, point);
            high = Vector2.Max(high, point);
        }
        return Rect.MinMaxRect(low.x - 8, low.y - 8, high.x + 8, high.y + 8);
    }

    void Aim() {
        if (step == null) return;
        shade.Holes.Clear();
        foreach (var spot in step.Spots) {
            if (!spot || !spot.gameObject.activeInHierarchy) continue;
            var hole = Around(spot);
            // Things in a row share one frame.
            int row = shade.Holes.FindIndex(h => h.Overlaps(hole) && Mathf.Abs(h.yMin - hole.yMin) < 6 && Mathf.Abs(h.yMax - hole.yMax) < 6);
            if (row < 0) { shade.Holes.Add(hole); continue; }
            var before = shade.Holes[row];
            shade.Holes[row] = Rect.MinMaxRect(Mathf.Min(before.xMin, hole.xMin), Mathf.Min(before.yMin, hole.yMin), Mathf.Max(before.xMax, hole.xMax), Mathf.Max(before.yMax, hole.yMax));
        }
        shade.SetVerticesDirty();
    }

    // The place that covers least of what the step is about, close to it.
    Vector2 BestPlace() {
        var size = panel.sizeDelta;
        var room = Area.rect.size / 2 - size / 2 - new Vector2(24 + Phone.EdgeOf(Area), 24);
        var tries = new List<Vector2> { Vector2.zero };
        foreach (var hole in shade.Holes) {
            tries.Add(new Vector2(hole.center.x, hole.yMax + size.y / 2 + 18));
            tries.Add(new Vector2(hole.center.x, hole.yMin - size.y / 2 - 18));
            tries.Add(new Vector2(hole.xMax + size.x / 2 + 18, hole.center.y));
            tries.Add(new Vector2(hole.xMin - size.x / 2 - 18, hole.center.y));
        }
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) tries.Add(new Vector2(x * room.x, y * room.y));
        var best = Vector2.zero;
        float least = float.MaxValue;
        foreach (var one in tries) {
            var spot = new Vector2(Mathf.Clamp(one.x, -room.x, room.x), Mathf.Clamp(one.y, -room.y, room.y));
            var mine = new Rect(spot - size / 2, size);
            float bad = 0;
            foreach (var hole in shade.Holes) {
                float wide = Mathf.Min(mine.xMax, hole.xMax) - Mathf.Max(mine.xMin, hole.xMin), high = Mathf.Min(mine.yMax, hole.yMax) - Mathf.Max(mine.yMin, hole.yMin);
                if (wide > 0 && high > 0) bad += wide * high * 10;
                bad += (hole.center - spot).magnitude;
            }
            if (bad >= least) continue;
            least = bad;
            best = spot;
        }
        return best;
    }

    void LateUpdate() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        shown = Mathf.MoveTowards(shown, step != null ? 1 : 0, dt * 5);
        group.alpha = shown;
        group.blocksRaycasts = step != null;
        if (step == null) {
            if (shown <= 0) gameObject.SetActive(false);
            return;
        }
        Aim();
        shade.Pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4);
    }
}
