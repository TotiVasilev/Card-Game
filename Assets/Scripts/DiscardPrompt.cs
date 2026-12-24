using System;
using UnityEngine;
using UnityEngine.UI;

// Asks the player to discard a card because the hand is too large. It lies across the middle of the table, so the
// whole board and the hand can still be seen.
public class DiscardPrompt : MonoBehaviour {
    Text question;
    MenuButton confirm;
    CanvasGroup group;

    public bool IsOpen { get; private set; }

    // Confirm is called when the player has decided to discard the chosen card.
    public static DiscardPrompt Create(Transform parent, Action confirm) {
        var look = ScreenLook.Get;
        var panel = ScreenLook.Add((RectTransform)parent, "Discard prompt", null, Vector2.zero, new Vector2(500, 96));
        panel.color = new Color(.02f, .025f, .05f, .94f);
        panel.raycastTarget = true;
        look.AddFrame(panel.rectTransform, 3);
        look.AddCrest(panel.rectTransform);
        var prompt = panel.gameObject.AddComponent<DiscardPrompt>();
        prompt.group = panel.gameObject.AddComponent<CanvasGroup>();
        prompt.question = look.Write(panel.transform, "", 21, new Vector2(0, 22), new Vector2(480, 34), TextAnchor.MiddleCenter, ScreenLook.Cream);
        prompt.confirm = MenuButton.Create(panel.transform, "", new Vector2(300, 40), 19, confirm);
        prompt.confirm.Rect.anchoredPosition = new Vector2(0, -20);
        panel.gameObject.SetActive(false);
        return prompt;
    }

    // Chosen is the card that would be discarded, or null as long as none is selected.
    public void Show(int tooMany, CardData chosen) {
        if (!IsOpen) {
            group.alpha = 0;
            gameObject.SetActive(true);
        }
        IsOpen = true;
        question.text = "Your hand is full. Discard " + (tooMany == 1 ? "a card" : tooMany + " cards") + ".";
        confirm.Button.interactable = chosen;
        confirm.Label.text = chosen ? "Discard " + chosen.CardName : "Choose a card";
    }

    public void Hide() {
        IsOpen = false;
        gameObject.SetActive(false);
    }

    void Update() => group.alpha = Mathf.MoveTowards(group.alpha, 1, Time.unscaledDeltaTime * 5);
}
