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

    public override string CardName => baseForm.displayName;
}
