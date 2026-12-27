using UnityEngine;

// Everyone who can stand on the board: champions and troops.
[CreateAssetMenu(menuName = "Cards/Champion")]
public class ChampionData : CardData {
    [System.Serializable]
    public class Form {
        public string displayName;
        public Sprite artwork;
        public int attack, defense;
        [TextArea] public string effect;
    }

    public string championId, faction = "Arthurian Legends";
    [Tooltip("A troop only has the base form. It has no ability and no signature item, and room for one universal item.")]
    public bool isTroop;
    public Form baseForm = new Form(), signatureForm = new Form(), finalForm = new Form();

    [Tooltip("What it does while it is on the board. The effect texts above describe it.")]
    public ChampionAbility ability;

    [Tooltip("Its attacks build up Edge. With enough of it the next one is a Perfect Strike.")]
    public bool usesEdge;

    [Header("Portrait")]
    [Tooltip("Middle of the face in the painting of the base form, from the top left corner (0, 0) to the bottom right (1, 1).")]
    public Vector2 face = new Vector2(.5f, .25f);
    [Tooltip("Size of the round portrait, compared to the height of the painting.")]
    [Range(.1f, 1)] public float faceSize = .4f;

    [Header("Effects")]
    [Tooltip("Animates the final form's artwork. Leave empty for no effect.")]
    public Material finalFormMaterial;
    [Tooltip("Name of the living film that the final form shows instead (folder Resources/Living Pictures). Usually empty.")]
    public string livingPicture;
    [Tooltip("For tall paintings: they fill the whole card, and the words lie on their lower part.")]
    public bool fullArt;
    [Tooltip("Color of the glow, sparks and hits that belong to this champion.")]
    public Color auraColor = new Color(1, .75f, .35f);

    // A champion has room for its signature item and one universal item, or for two universal items.
    public int ItemSlots => isTroop ? 1 : 2;
    public string Kind => isTroop ? "Troop" : "Champion";

    public override string CardName => baseForm.displayName;
}
