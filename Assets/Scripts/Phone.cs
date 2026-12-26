using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// What is different on a phone: fingers instead of a mouse, and a small, wide screen.
public static class Phone {
    // For trying all of it on a computer.
    public static bool Pretend { get; set; }
    // How much of the screen's height the camera takes from a side then.
    public static float PretendEdge { get; set; }
    public static bool On => Application.isMobilePlatform || Pretend;

    // A finger that has left the screen doesn't point at anything any more. A mouse always does.
    public static bool Points => Pointer.current != null && (!On || Pointer.current.press.isPressed);

    // The escape key, which is also Android's way back. A phone has several keyboards, and the way back comes from one that
    // was never used before. A key only notices short presses after it was asked once, so all of them are asked every time.
    public static bool Escapes {
        get {
            bool pressed = false;
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++) if (devices[i] is Keyboard keyboard && keyboard.escapeKey.wasPressedThisFrame) pressed = true;
            return pressed;
        }
    }
    public static bool WantsBack => On && Escapes;

    // Fingers are never completely still. Without this, many taps would count as dragging.
    public static void SteadyFingers() {
        if (On && EventSystem.current) EventSystem.current.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(Screen.height * .022f));
    }

    // The room that the camera and the round corners take from a side of the screen, in the units inside of something.
    // It counts for both sides, because a phone can be turned around.
    public static float EdgeOf(RectTransform inside) {
        if (!On) return 0;
        var canvas = inside.GetComponentInParent<Canvas>().rootCanvas;
        float grown = inside.lossyScale.x / canvas.transform.lossyScale.x;
        if (Pretend) return PretendEdge * ((RectTransform)canvas.transform).rect.height / grown;
        return Mathf.Max(Screen.safeArea.xMin, Screen.width - Screen.safeArea.xMax) / canvas.scaleFactor / grown;
    }

    // Small letters are much larger on a phone, large ones stay.
    public static int Letters(int size) => On && size < 27 ? Mathf.RoundToInt(size + (27 - size) * .6f) : size;

    // Lets a text shrink instead of leaving its room.
    public static void Fit(UnityEngine.UI.Text text, int smallest) {
        if (!On) return;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Min(smallest, text.fontSize);
        text.resizeTextMaxSize = text.fontSize;
        text.verticalOverflow = VerticalWrapMode.Truncate;
    }

    // Right after the start a phone may still be turning its screen, and what is on it has the wrong shape until then.
    public static System.Collections.IEnumerator WaitForScreen(RectTransform screen) {
        if (!On) yield break;
        var before = Vector2.zero;
        int still = 0;
        for (float limit = Time.unscaledTime + 5; still < 4 && Time.unscaledTime < limit;) {
            yield return null;
            var size = screen.rect.size;
            bool right = size.x > size.y && (Pretend || Screen.width > Screen.height && Mathf.Abs(size.x / size.y / Screen.width * Screen.height - 1) < .02f);
            still = right && (size - before).sqrMagnitude < 1 ? still + 1 : 0;
            before = size;
        }
    }

    // Makes a screen that fills its parent larger on a phone, as long as 1280 units still fit side by side. There is less
    // room from top to bottom inside of it then.
    public static void Enlarge(RectTransform screen, float most) {
        if (!On) return;
        if (!screen.TryGetComponent<Enlarged>(out var keeper)) (keeper = screen.gameObject.AddComponent<Enlarged>()).Most = most;
        var room = keeper.Room = ((RectTransform)screen.parent).rect.size;
        float grown = Mathf.Clamp((room.x - 2 * EdgeOf((RectTransform)screen.parent)) / 1280, 1, most);
        screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f);
        screen.sizeDelta = room / grown;
        screen.anchoredPosition = Vector2.zero;
        screen.localScale = new Vector3(grown, grown, 1);
    }

    // How high a page is that was made for 800. On a computer it can be higher, but everything stays in the middle.
    public static float HeightOf(RectTransform page) => On ? Mathf.Min(800, page.rect.height) : 800;

    // Says things the way they are done with a finger.
    public static string Words(string words) {
        if (!On || string.IsNullOrEmpty(words)) return words;
        words = words.Replace("Hold the left mouse button on", "Keep your finger on").Replace("Hold the mouse button", "Hold your finger down").Replace("point at", "tap");
        return Regex.Replace(Regex.Replace(words, @"\bClick", "Tap"), @"\bclick", "tap");
    }
}

// Keeps such a screen as large as its parent, whatever happens to that.
public class Enlarged : MonoBehaviour {
    public float Most { get; set; }
    public Vector2 Room { get; set; }

    void Update() {
        if (((RectTransform)transform.parent).rect.size != Room) Phone.Enlarge((RectTransform)transform, Most);
    }
}
