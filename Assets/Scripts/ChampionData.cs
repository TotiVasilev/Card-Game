using UnityEngine;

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
    public Sprite factionEmblem;
    public Form baseForm = new Form(), signatureForm = new Form(), finalForm = new Form();

    [Tooltip("What it does while it is on the board. The effect texts above describe it.")]
    public ChampionAbility ability;

    [Header("Effects")]
    [Tooltip("Animates the final form's artwork. Leave empty for no effect.")]
    public Material finalFormMaterial;
    [Tooltip("Color of the glow, sparks and hits that belong to this champion.")]
    public Color auraColor = new Color(1, .75f, .35f);

    public override string CardName => baseForm.displayName;
}
