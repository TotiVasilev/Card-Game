using UnityEngine;
using UnityEngine.Rendering;

// The materials of the summoning gate. There is one asset, "Summon Look" in the Resources folder.
[CreateAssetMenu(fileName = "Summon Look", menuName = "Cards/Summon Look")]
public class SummonLook : ScriptableObject {
    public Material metal, gem, sky, glow, grandReveal;
    [Tooltip("Bloom and the other effects of the camera.")]
    public VolumeProfile camera;
    [Header("Light of the gate")]
    [UnityEngine.Serialization.FormerlySerializedAs("champions")]
    [ColorUsage(false, true)] public Color gate = new Color(1, .62f, .24f);
    [Header("Light of the ranks")]
    [ColorUsage(false, true)] public Color[] ranks = { new Color(.55f, .68f, .85f), new Color(.16f, .5f, 1.25f), new Color(.85f, .24f, 1.5f), new Color(1.8f, .86f, .2f) };

    static SummonLook loaded;
    public static SummonLook Get => loaded ? loaded : loaded = Resources.Load<SummonLook>("Summon Look");

    public Color Of(Rarity rarity) => ranks[(int)rarity];
}
