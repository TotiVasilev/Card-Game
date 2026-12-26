using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Darkens the table and lets the player pick one of a few cards. Clicking anywhere else cancels.
public class CardChoice : MonoBehaviour {
    Text title;
    Transform row;
    Action<Card> chosen;

    public bool IsOpen => gameObject.activeSelf;

    public static CardChoice Create(Transform parent, Font font) {
        var choice = new GameObject("Card choice", typeof(RectTransform)).AddComponent<CardChoice>();
        Fill(choice.transform, parent);
        var shade = choice.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .72f);
        var cancel = choice.gameObject.AddComponent<Button>();
        cancel.transition = Selectable.Transition.None;
        cancel.onClick.AddListener(() => choice.Finish(null));

        choice.title = new GameObject("Title", typeof(RectTransform)).AddComponent<Text>();
        Fill(choice.title.transform, choice.transform);
        choice.title.rectTransform.offsetMin = new Vector2(0, 440);
        choice.title.font = font;
        choice.title.fontSize = 30;
        choice.title.alignment = TextAnchor.MiddleCenter;
        choice.title.color = new Color(1, .91f, .73f);
        choice.title.raycastTarget = false;

        choice.row = new GameObject("Cards", typeof(RectTransform)).transform;
        choice.row.SetParent(choice.transform, false);
        choice.gameObject.SetActive(false);
        return choice;
    }

    public static void Fill(Transform child, Transform parent) {
        var rect = (RectTransform)child;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // MakeFace creates the picture of a card under the given parent. The answer is null when the player cancels.
    public void Open(string question, List<Card> cards, Func<Card, Transform, GameObject> makeFace, Action<Card> answer) {
        Clear();
        SoundPlayer.Play(Sound.Page);
        title.text = question;
        chosen = answer;
        // Cards only set themselves up when they are created under something visible.
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        float spacing = Mathf.Min(220, 1100f / cards.Count);
        for (int i = 0; i < cards.Count; i++) {
            var card = cards[i];
            var face = makeFace(card, row);
            var rect = (RectTransform)face.transform;
            rect.anchoredPosition = new Vector2((i - (cards.Count - 1) / 2f) * spacing, 0);
            rect.localScale = Vector3.one;
            // Here the card is only a button. Its glow lights up under the pointer.
            var motion = face.GetComponent<CardMotion>();
            motion.enabled = false;
            motion.glow.color = new Color(1, .8f, .35f);
            var button = face.AddComponent<Button>();
            button.targetGraphic = motion.glow;
            var colors = button.colors;
            colors.normalColor = new Color(1, 1, 1, .2f);
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() => Finish(card));
        }
    }

    public void Close() {
        chosen = null;
        Clear();
        gameObject.SetActive(false);
    }

    public void Cancel() => Finish(null);

    void Finish(Card card) {
        var answer = chosen;
        Close();
        answer?.Invoke(card);
    }

    void Clear() { foreach (Transform child in row) Destroy(child.gameObject); }
}
