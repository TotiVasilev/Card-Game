using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// One line of text the player can change: a click starts it, Enter or a click elsewhere ends it.
public class NameField : MonoBehaviour, IPointerClickHandler {
    public event Action<string> Changed;
    public bool Typing { get; private set; }

    Text words, hint;
    Image box;
    string value = "", before = "";
    int longest;
    Keyboard heard;
    // The one that a phone shows on its screen.
    TouchScreenKeyboard touch;

    public static NameField Create(RectTransform parent, Vector2 position, Vector2 size, int longest) {
        var look = ScreenLook.Get;
        var box = ScreenLook.Add(parent, "Name", null, position, size);
        box.raycastTarget = true;
        look.AddFrame(box.rectTransform, 2);
        var field = box.gameObject.AddComponent<NameField>();
        field.box = box;
        field.longest = longest;
        field.words = look.Write(box.transform, "", 22, new Vector2(0, 1), size - new Vector2(16, 0), TextAnchor.MiddleCenter, ScreenLook.Cream);
        field.hint = look.Write(box.transform, Phone.Words("Click to rename"), 12, new Vector2(0, -size.y / 2 - 9), size, TextAnchor.MiddleCenter, new Color(.72f, .72f, .78f, .8f));
        field.Paint();
        return field;
    }

    public string Value {
        get => value;
        set { this.value = value; Stop(false); Paint(); }
    }

    public void OnPointerClick(PointerEventData e) {
        if (Typing) return;
        Typing = true;
        before = value;
        heard = Keyboard.current;
        if (TouchScreenKeyboard.isSupported) touch = TouchScreenKeyboard.Open(value, TouchScreenKeyboardType.Default, false, false, false, false, "", longest);
        else if (heard != null) heard.onTextInput += Hear;
        SoundPlayer.Play(Sound.CardPick);
        Paint();
    }

    void Hear(char letter) {
        if (letter == '\b') { if (value.Length > 0) value = value.Substring(0, value.Length - 1); }
        else if (!char.IsControl(letter) && !char.IsSurrogate(letter) && value.Length < longest) value += letter;
        Paint();
    }

    void Stop(bool keep) {
        if (heard != null) heard.onTextInput -= Hear;
        heard = null;
        if (touch != null) touch.active = false;
        touch = null;
        if (!Typing) return;
        Typing = false;
        if (!keep) return;
        value = value.Trim();
        if (value.Length == 0) value = before;
        if (value != before) Changed?.Invoke(value);
        Paint();
    }

    void OnDisable() => Stop(true);

    void Update() {
        if (!Typing) return;
        if (touch != null) {
            value = touch.text;
            if (value.Length > longest) value = value.Substring(0, longest);
            if (touch.status == TouchScreenKeyboard.Status.Canceled) value = before;
            if (touch.status != TouchScreenKeyboard.Status.Visible) Stop(true); else Paint();
            return;
        }
        var keyboard = Keyboard.current;
        var pointer = Pointer.current;
        bool elsewhere = pointer != null && pointer.press.wasPressedThisFrame && !RectTransformUtility.RectangleContainsScreenPoint(box.rectTransform, pointer.position.ReadValue(), box.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : box.canvas.worldCamera);
        if (elsewhere || keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) Stop(true);
        else Paint();
    }

    void Paint() {
        words.text = value + (Typing && Time.unscaledTime % 1 < .55f ? "|" : "");
        box.color = Typing ? new Color(.16f, .12f, .06f, .95f) : new Color(1, 1, 1, .05f);
        hint.enabled = !Typing;
    }
}
