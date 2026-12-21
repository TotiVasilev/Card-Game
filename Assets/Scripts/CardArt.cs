using UnityEngine;
using UnityEngine.UI;

public static class CardArt {
    // Sizes an image to fill the window without stretching the picture. The mask above it crops the rest.
    public static void Cover(Image image, Vector2 window) {
        if (!image.sprite) { image.rectTransform.sizeDelta = window; return; }
        var size = image.sprite.rect.size;
        image.rectTransform.sizeDelta = size * Mathf.Max(window.x / size.x, window.y / size.y);
    }
}
