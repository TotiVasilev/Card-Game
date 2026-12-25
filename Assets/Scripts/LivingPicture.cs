using UnityEngine;
using UnityEngine.UI;

// Plays a film on a picture, in place of the still painting. The painting stays visible until the film is loaded.
public class LivingPicture : MonoBehaviour {
    Graphic picture;
    Material still;
    string wanted;
    LivingFilm film;

    // Without the name of a film this only gives the picture its usual material.
    public static void Show(Graphic picture, string name, Material material) {
        var living = picture.GetComponent<LivingPicture>();
        if (string.IsNullOrEmpty(name)) {
            if (living) living.Play(null, material);
            picture.material = material;
            return;
        }
        if (!living) living = picture.gameObject.AddComponent<LivingPicture>();
        living.picture = picture;
        living.Play(name, material);
    }

    void Play(string name, Material material) {
        still = material;
        if (wanted != name) {
            Release();
            wanted = name;
            if (wanted != null && isActiveAndEnabled) film = LivingFilm.Borrow(wanted);
        }
        if (wanted != null) picture.material = film != null && film.Ready ? film.Material : still;
    }

    void OnEnable() {
        if (wanted == null || film != null) return;
        film = LivingFilm.Borrow(wanted);
        picture.material = film.Ready ? film.Material : still;
    }

    void OnDisable() => Release();

    void Release() {
        film?.Return();
        film = null;
    }

    void Update() {
        if (film == null) return;
        film.Tick();
        // While a card dissolves it has another material, and keeps it.
        if (film.Ready && picture.material == (still ? still : picture.defaultMaterial)) picture.material = film.Material;
    }
}
