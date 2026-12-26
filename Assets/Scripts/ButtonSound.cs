using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Makes a button heard, under the pointer and when it is pressed. A button that can't be used stays silent.
[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour, IPointerEnterHandler {
    Button button;

    void Awake() {
        button = GetComponent<Button>();
        button.onClick.AddListener(() => SoundPlayer.Play(Sound.Button));
    }

    public void OnPointerEnter(PointerEventData e) {
        if (button.interactable && !Phone.On) SoundPlayer.Play(Sound.Hover);
    }
}
