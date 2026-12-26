using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

// The screen for playing with a friend: open a room and get a code, or type in the code of a friend.
public class FriendPage : MonoBehaviour {
    const int CodeLength = 6;
    static readonly Color Quiet = new Color(.72f, .72f, .78f), Wrong = new Color(1, .5f, .4f);

    FriendRoom room;
    CanvasGroup hostPanel, joinPanel;
    MenuButton create, copy, closeRoom, join, paste, deck;
    Text hostHint, code, joinHint, problem;
    readonly Text[] letters = new Text[CodeLength];
    readonly Image[] boxes = new Image[CodeLength];
    string typed = "";
    float copied;
    // The one that a phone shows on its screen.
    TouchScreenKeyboard touch;

    public static FriendPage Create(RectTransform parent, FriendRoom room) {
        var root = new GameObject("Friend page", typeof(RectTransform));
        CardChoice.Fill(root.transform, parent);
        var page = root.AddComponent<FriendPage>();
        page.room = room;
        page.Build();
        return page;
    }

    CanvasGroup AddPanel(string title, float x) {
        var look = ScreenLook.Get;
        var panel = ScreenLook.Add((RectTransform)transform, title, null, new Vector2(x, 20), new Vector2(480, 360));
        panel.color = new Color(.03f, .035f, .07f, .94f);
        look.AddFrame(panel.rectTransform, 3);
        look.AddCrest(panel.rectTransform);
        look.Write(panel.transform, title, 32, new Vector2(0, 124), new Vector2(420, 46), TextAnchor.MiddleCenter, ScreenLook.Cream);
        return panel.gameObject.AddComponent<CanvasGroup>();
    }

    static MenuButton AddButton(Component parent, string words, Vector2 position, Vector2 size, Action click) {
        var button = MenuButton.Create(parent.transform, words, size, 23, click);
        button.Rect.anchoredPosition = position;
        return button;
    }

    void Build() {
        var look = ScreenLook.Get;
        hostPanel = AddPanel("Create a room", -260);
        hostHint = look.Write(hostPanel.transform, "", 18, new Vector2(0, 66), new Vector2(400, 60), TextAnchor.MiddleCenter, Quiet);
        code = look.Write(hostPanel.transform, "", 64, new Vector2(0, -4), new Vector2(440, 80), TextAnchor.MiddleCenter, ScreenLook.Gold);
        // Codes are read out loud, so they are in the plain letters.
        code.font = look.body;
        create = AddButton(hostPanel, "Create room", new Vector2(0, -20), new Vector2(260, 60), room.Open);
        copy = AddButton(hostPanel, "Copy code", new Vector2(-104, -112), new Vector2(190, 54), () => {
            GUIUtility.systemCopyBuffer = room.Code;
            copied = 1.5f;
        });
        closeRoom = AddButton(hostPanel, "Cancel", new Vector2(104, -112), new Vector2(190, 54), () => room.Close());

        joinPanel = AddPanel("Join a room", 260);
        joinHint = look.Write(joinPanel.transform, "", 18, new Vector2(0, 66), new Vector2(400, 60), TextAnchor.MiddleCenter, Quiet);
        for (int i = 0; i < CodeLength; i++) {
            var place = new Vector2((i - (CodeLength - 1) / 2f) * 62, -10);
            boxes[i] = ScreenLook.Add((RectTransform)joinPanel.transform, "Box", null, place, new Vector2(54, 66));
            letters[i] = look.Write(joinPanel.transform, "", 38, place, new Vector2(54, 66), TextAnchor.MiddleCenter, ScreenLook.Cream);
            letters[i].font = look.body;
        }
        if (Phone.On) {
            var row = ScreenLook.Add((RectTransform)joinPanel.transform, "Type", null, new Vector2(0, -10), new Vector2(380, 80));
            row.color = Color.clear;
            row.raycastTarget = true;
            row.gameObject.AddComponent<Button>().onClick.AddListener(OpenKeyboard);
        }
        paste = AddButton(joinPanel, "Paste", new Vector2(-104, -112), new Vector2(190, 54), Paste);
        join = AddButton(joinPanel, "Join", new Vector2(104, -112), new Vector2(190, 54), () => {
            if (room.State == RoomState.Joining) room.Close();
            else TryJoin();
        });

        look.Write(transform, "Your deck", 18, new Vector2(0, -200), new Vector2(400, 26), TextAnchor.MiddleCenter, Quiet);
        deck = AddButton(this, "", new Vector2(0, -242), new Vector2(330, 54), NextDeck);
        problem = look.Write(transform, "", 21, new Vector2(0, -316), new Vector2(900, 40), TextAnchor.MiddleCenter, Wrong);
        Show();
    }

    static void NextDeck() {
        var decks = Collection.Mine.UsableDecks;
        if (decks.Count > 0) DeckList.Get.Chosen = decks[(decks.IndexOf(DeckList.Get.Chosen) + 1) % decks.Count];
    }

    void OnEnable() => typed = "";

    void OnDisable() {
        if (touch != null) touch.active = false;
        touch = null;
    }

    void Update() {
        // Only while this screen is the one in front.
        if (room.State == RoomState.Closed && GetComponentInParent<CanvasGroup>().blocksRaycasts) ReadKeys();
        copied -= Time.unscaledDeltaTime;
        // The keyboard of a phone covers the lower half of the screen. The boxes move up, to stay visible.
        var panel = (RectTransform)joinPanel.transform;
        panel.anchoredPosition = new Vector2(260, Mathf.MoveTowards(panel.anchoredPosition.y, touch != null ? 145 : 20, 900 * Time.unscaledDeltaTime));
        Show();
    }

    // ---------- Typing the code ----------

    void OpenKeyboard() {
        if (room.State != RoomState.Closed) return;
        SoundPlayer.Play(Sound.CardPick);
        touch = TouchScreenKeyboard.Open(typed, TouchScreenKeyboardType.ASCIICapable, false, false, false, false, "Room code");
    }

    void ReadTouchKeyboard() {
        string before = typed;
        typed = "";
        Type(touch.text);
        // Takes away letters that codes don't have.
        if (before != typed && touch.text.Length > CodeLength) touch.text = typed;
        if (touch.status == TouchScreenKeyboard.Status.Visible) return;
        bool done = touch.status == TouchScreenKeyboard.Status.Done;
        touch = null;
        if (done) TryJoin();
    }

    void ReadKeys() {
        if (touch != null) { ReadTouchKeyboard(); return; }
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.ctrlKey.isPressed) {
            if (keyboard.vKey.wasPressedThisFrame) Paste();
            return;
        }
        if (keyboard.backspaceKey.wasPressedThisFrame && typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) TryJoin();
        foreach (var key in keyboard.allKeys)
            if (key != null && key.wasPressedThisFrame && LetterOf(key) is char letter) Type(letter.ToString());
    }

    // What is printed on the key. With letters that codes don't have, such as Cyrillic ones, the key's place counts.
    static char? LetterOf(KeyControl key) {
        string printed = key.displayName;
        if (printed != null && printed.Length == 1 && IsForCodes(printed[0])) return printed[0];
        string place = key.keyCode.ToString().Replace("Digit", "").Replace("Numpad", "");
        return place.Length == 1 && IsForCodes(place[0]) ? place[0] : (char?)null;
    }

    static bool IsForCodes(char letter) => letter >= '0' && letter <= '9' || letter >= 'A' && letter <= 'Z' || letter >= 'a' && letter <= 'z';

    void Type(string text) {
        // Takes away what was wrong with the last code.
        if (room.Problem.Length > 0) room.Close();
        foreach (char letter in text)
            if (IsForCodes(letter) && typed.Length < CodeLength) typed += char.ToUpperInvariant(letter);
    }

    void Paste() {
        typed = "";
        Type((GUIUtility.systemCopyBuffer ?? "").Trim());
    }

    void TryJoin() {
        if (typed.Length == CodeLength) room.Join(typed);
    }

    // ---------- Display ----------

    void Show() {
        var state = room.State;
        bool hosting = state == RoomState.Opening || state == RoomState.Waiting, joining = state == RoomState.Joining;
        SetUsable(hostPanel, !joining);
        SetUsable(joinPanel, !hosting);

        hostHint.text = state == RoomState.Waiting ? Phone.On ? "Give this code to your friend. You can\nleave the game to send it to them." : "Give this code to your friend.\nThe match starts when they join."
            : "You get a code to send to your friend.";
        code.text = state == RoomState.Waiting ? room.Code : state == RoomState.Opening ? "..." : "";
        create.gameObject.SetActive(!hosting);
        copy.gameObject.SetActive(state == RoomState.Waiting);
        copy.Label.text = copied > 0 ? "Copied" : "Copy code";
        closeRoom.gameObject.SetActive(hosting);
        closeRoom.Rect.anchoredPosition = new Vector2(state == RoomState.Waiting ? 104 : 0, -112);

        joinHint.text = joining ? room.HostIsOut ? "Your friend is not in the game right now.\nThe match starts when they are back." : "Joining the room..." : Phone.On ? "Tap here and type the code\nyour friend gave you." : "Type the code your friend gave you.";
        for (int i = 0; i < CodeLength; i++) {
            letters[i].text = i < typed.Length ? typed[i].ToString() : "";
            bool next = i == typed.Length && state == RoomState.Closed;
            boxes[i].color = next ? new Color(1, .74f, .3f, .2f + .12f * Mathf.Sin(Time.unscaledTime * 4)) : new Color(1, 1, 1, .08f);
        }
        paste.gameObject.SetActive(!joining);
        join.Label.text = joining ? "Cancel" : "Join";
        join.Rect.anchoredPosition = new Vector2(joining ? 0 : 104, -112);
        join.Button.interactable = joining || typed.Length == CodeLength;
        join.Label.canvasRenderer.SetAlpha(join.Button.interactable ? 1 : .45f);

        deck.Label.text = DeckList.Get.Chosen.Title;
        problem.text = room.Problem;
    }

    static void SetUsable(CanvasGroup panel, bool usable) {
        panel.alpha = usable ? 1 : .35f;
        panel.blocksRaycasts = usable;
    }
}
