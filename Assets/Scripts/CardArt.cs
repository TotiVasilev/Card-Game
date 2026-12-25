using UnityEngine;
using UnityEngine.UI;

public static class CardArt {
    // Sizes an image to fill the window without stretching the picture. The mask above it crops the rest.
    public static void Cover(Image image, Vector2 window) => Size(image, window, true);

    // Sizes an image so the whole picture is visible inside the window.
    public static void Fit(Image image, Vector2 window) => Size(image, window, false);

    static void Size(Image image, Vector2 window, bool cover) {
        if (!image.sprite) { image.rectTransform.sizeDelta = window; return; }
        var size = image.sprite.rect.size;
        float x = window.x / size.x, y = window.y / size.y;
        image.rectTransform.sizeDelta = size * (cover ? Mathf.Max(x, y) : Mathf.Min(x, y));
    }

    // The whole painting, and a blur of it that fills the rest of the card.
    public static void Show(Sprite picture, Image artwork, Image backdrop, Vector2 window) {
        artwork.sprite = backdrop.sprite = picture;
        artwork.color = picture ? Color.white : new Color(.22f, .25f, .3f);
        backdrop.enabled = picture;
        Fit(artwork, window);
        // A narrow painting leaves room beside it, and a wide one above and below: the shader reads its width from the
        // red of the backdrop, and its share of the height from the green.
        float width = artwork.rectTransform.sizeDelta.x, height = artwork.rectTransform.sizeDelta.y;
        bool narrow = width < window.x - 1;
        backdrop.color = new Color(narrow ? Mathf.LinearToGammaSpace(width / backdrop.rectTransform.rect.width) : 1, height < window.y - 1 ? Mathf.LinearToGammaSpace(height / window.y) : 1, 1);
    }
}
