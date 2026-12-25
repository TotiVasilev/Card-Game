using System.IO;
using UnityEditor;
using UnityEngine;

// Shortcuts for trying things out, in the menu Tools > Collection. They change the collection of this computer, and
// they don't exist in the finished game.
public static class CollectionTools {
    const string Menu = "Tools/Collection/";

    [MenuItem(Menu + "Give 10 000 crystals")]
    static void GiveCrystals() => Tell(() => Collection.Mine.Earn(10000));

    [MenuItem(Menu + "Give 2 000 echoes")]
    static void GiveEchoes() => Tell(() => Collection.Mine.Earn(0, 2000));

    [MenuItem(Menu + "Own every card")]
    static void OwnEverything() => Tell(() => Collection.Mine.Give(CardCatalog.All));

    [MenuItem(Menu + "Start over...")]
    static void StartOver() {
        if (!EditorUtility.DisplayDialog("Start over", "All cards, crystals, echoes and decks you have built on this computer are deleted. The next time you press Play you choose a first deck again.", "Start over", "Cancel")) return;
        Collection.StartOver();
        Debug.Log("The collection is empty.");
    }

    [MenuItem(Menu + "Start over...", true)]
    static bool CanStartOver() => !Application.isPlaying;

    [MenuItem(Menu + "Show the file")]
    static void ShowFile() => EditorUtility.RevealInFinder(File.Exists(Collection.FilePath) ? Collection.FilePath : Application.persistentDataPath);

    static void Tell(System.Action change) {
        // Everybody starts with a deck of their choice, so that comes first.
        if (!Collection.Mine.HasStarted) { Debug.LogWarning("Press Play and choose your first deck, then try again."); return; }
        change();
        Debug.Log("You have " + Collection.Mine.Crystals.ToString("N0") + " crystals and " + Collection.Mine.Echoes.ToString("N0") + " echoes.");
    }
}
