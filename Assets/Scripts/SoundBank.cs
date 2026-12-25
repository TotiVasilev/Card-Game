using System;
using System.Collections.Generic;
using UnityEngine;

// Everything that can be heard besides the music. New ones go at the end, because the asset remembers their numbers.
public enum Sound {
    Hover, Button, Denied, Page, Close,
    CardHover, CardPick, CardDraw, CardShuffle, CardPlace, CardDiscard,
    CoinToss, CoinLand, YourTurn, Tick, TimeUp, Battle,
    Weapon, Armor, Evolve, FinalForm, Support, Field,
    Swing, Slash, Hit, HeavyHit, Guard, Crumble, LifeLost,
    Beam, Lightning, Blast, Heal, Boost, Ward, Freeze, Poison,
    Victory, Defeat,
    SummonOffer, SummonCharge, SummonLock, SummonInhale, SummonBurst, SummonFly, SummonLand,
    RevealCommon, RevealRare, RevealSuper, RevealKnock, GrandLines, GrandHit, EchoGain
}

// The music and sounds of the game. There is one asset, "Sounds" in the Resources folder, where they can be replaced.
[CreateAssetMenu(fileName = "Sounds", menuName = "Cards/Sounds")]
public class SoundBank : ScriptableObject {
    [Serializable]
    public class Effect {
        public Sound sound;
        [Tooltip("One of them is played, never the same twice in a row.")]
        public AudioClip[] clips;
        [Range(0, 1)] public float volume = .6f;
        [Tooltip("How much higher or lower it can get by chance.")]
        [Range(0, .3f)] public float variation = .05f;
    }

    [Serializable]
    public class Track {
        public AudioClip clip;
        [Range(0, 1)] public float volume = .5f;
    }

    public Track[] menuMusic, matchMusic;
    public List<Effect> effects = new List<Effect>();

    static SoundBank loaded;
    public static SoundBank Get => loaded ? loaded : loaded = Resources.Load<SoundBank>("Sounds");

    public Effect Find(Sound sound) => effects.Find(e => e.sound == sound);
}
