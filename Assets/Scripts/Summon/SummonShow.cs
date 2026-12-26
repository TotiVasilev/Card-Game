using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Directs a summon: the crystals are offered, the player breaks the seal, the gate bursts, the cards arrive, and each of
// them is turned over. What the player gets was decided and saved before. The light only ever turns into something
// better than it looked, never into less.
public class SummonShow : MonoBehaviour {
    public enum Step { Idle, Opening, Cards, Finished }

    const float Knock = .4f;

    public Step Now { get; private set; }
    // Words for the player about what to do.
    public string Hint { get; private set; } = "";
    public bool CanRevealAll => Now == Step.Cards && !revealingAll && cards.Any(c => !c.Revealed && !c.Busy);
    public IReadOnlyList<SummonCard> Cards => cards;
    public SummonCard Pointed { get; private set; }
    public bool ShowsPainting => grand && grand.Running;

    // Where the pointer is on the picture, from 0 to 1. Null when it is somewhere else.
    public Vector2? Pointer { get; set; }
    // The mouse button or the space bar is held down.
    public bool Pressing { get; set; }
    // While a card is shown large, the pointer doesn't move the ones behind it.
    public bool Frozen { get; set; }
    // Where echoes fly to on the picture, and what happens when some arrive.
    public Func<Vector2> EchoPlace = () => new Vector2(.9f, .95f);
    public Action<int> EchoesArrived;

    SummonStage stage;
    CardView championPrefab;
    Func<CardData, Transform, GameObject> makeFace;
    GrandReveal grand;
    List<Summoned> results;
    readonly List<SummonCard> cards = new List<SummonCard>();
    // Lights that only stay for a moment.
    readonly List<SummonStage.Light2> passing = new List<SummonStage.Light2>();
    readonly List<GameObject> crystals = new List<GameObject>();
    Rarity best;
    bool revealingAll, hiddenGold, tunnel;
    // A card that has the stage for itself.
    SummonCard star;
    Color tunnelColor;
    float tunnelLight;

    static SummonLook Look => SummonLook.Get;

    public static SummonShow Create(Transform parent, SummonStage stage, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace) {
        var show = parent.gameObject.AddComponent<SummonShow>();
        show.stage = stage;
        show.championPrefab = championPrefab;
        show.makeFace = makeFace;
        show.grand = GrandReveal.Create(stage);
        return show;
    }

    // ---------- Beginning and end ----------

    public void Begin(List<Summoned> results) {
        Clear();
        this.results = results;
        best = results.Max(r => r.Rarity);
        // Now and then the gate keeps the best news to itself, and the card itself tells it.
        hiddenGold = best == Rarity.UltraRare && Random.value < .3f;
        Now = Step.Opening;
        StartCoroutine(Opening());
    }

    // Leaves the cards and returns to the gate.
    public void Close() {
        Clear();
        Now = Step.Idle;
        stage.Rest(Look.gate);
    }

    void Clear() {
        StopAllCoroutines();
        if (grand) grand.Stop();
        ClearPassing();
        foreach (var card in cards) if (card) Destroy(card.gameObject);
        cards.Clear();
        star = Pointed = null;
        revealingAll = tunnel = false;
        Hint = "";
    }

    void ClearPassing() {
        foreach (var light in passing) stage.Remove(light);
        passing.Clear();
        foreach (var crystal in crystals) {
            if (!crystal) continue;
            Destroy(crystal.GetComponent<MeshRenderer>().material);
            Destroy(crystal);
        }
        crystals.Clear();
    }

    // Goes straight to the next moment that matters: the cards, and then all of them turned over.
    public void Skip() {
        if (Now == Step.Opening) {
            StopAllCoroutines();
            ClearPassing();
            while (cards.Count < results.Count) MakeCard(cards.Count);
            foreach (var card in cards) SetDown(card);
            stage.Flash(.5f);
            SoundPlayer.Play(Sound.SummonLand);
            BeginCards();
            stage.Jump();
        } else if (Now == Step.Cards) {
            StopAllCoroutines();
            grand.Stop();
            ClearPassing();
            star = null;
            foreach (var card in cards) {
                SetDown(card);
                card.Turn = 0;
                card.Light = card.Result.Rarity;
                card.Revealed = true;
                card.ShowTag();
            }
            stage.Flash(.35f);
            SoundPlayer.Play(best == Rarity.UltraRare ? Sound.RevealSuper : Sound.RevealRare);
            BeginEnd();
        }
    }

    // Where a card stays while nothing happens to it.
    void SetDown(SummonCard card) {
        card.gameObject.SetActive(true);
        card.Busy = card.Dimmed = false;
        card.OnTop = false;
        card.Size = 1;
        card.Trembling = card.Lift = card.GlowBoost = 0;
        card.Seat = card.Home;
        card.SeatTurn = card.HomeTurn;
        if (!card.Revealed) card.Turn = 180;
    }

    IEnumerator Over(float seconds, Action<float> show = null) {
        for (float t = 0; t < 1; t += Time.deltaTime / seconds) {
            show?.Invoke(t);
            yield return null;
        }
        show?.Invoke(1);
    }

    static float Smooth(float t) => t * t * (3 - 2 * t);
    static float Out(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

    // ---------- The gate ----------

    IEnumerator Opening() {
        stage.Glide = 2.4f;
        stage.EyePlace = new Vector3(0, 0, -13.4f);
        stage.EyeTarget = Vector3.zero;
        stage.EyeWidth = 40;
        stage.Mood = Look.gate;
        SoundPlayer.Play(Sound.SummonFly, .6f);
        yield return Over(.45f);

        int count = results.Count;
        for (int i = 0; i < count; i++) {
            StartCoroutine(Offer(i, count));
            yield return Over(count > 1 ? .115f : .1f);
        }
        yield return Over(.8f);
        // The cards are made while there is time.
        for (int i = 0; i < count; i++) {
            MakeCard(i);
            yield return null;
        }
        yield return Seal();
        yield return Collapse();
        yield return Arrival();
        BeginCards();
    }

    // A crystal flies from the player into its socket, or a single one into the core.
    IEnumerator Offer(int index, int count) {
        var crystal = stage.Solid("Crystal", stage.World, SummonShapes.Gem(6, .5f, .24f, .14f), Look.gem);
        crystals.Add(crystal.gameObject);
        var material = crystal.GetComponent<MeshRenderer>().material;
        material.SetColor("_Glow", new Color(.4f, .8f, 1.3f));
        material.SetFloat("_Power", 1.2f);
        var light = Passing("Crystal light", SummonStage.Style.Halo, 1.7f);
        light.Color = new Color(.35f, .75f, 1.2f);
        light.Amount = .9f;
        var from = stage.RayFrom(new Vector2(.86f, 1.06f)).GetPoint(7);
        float side = Random.Range(-1f, 1f);
        yield return Over(.62f, t => {
            var to = count > 1 ? stage.SocketPlace(index) : stage.World.position + Vector3.back * .8f;
            float ease = t * t * (2 - t);
            crystal.position = Vector3.Lerp(from, to, ease) + new Vector3(side, 1.2f, -1.6f) * Mathf.Sin(t * Mathf.PI);
            crystal.rotation = Quaternion.Euler(t * 500, t * 380 + side * 90, 0);
            light.transform.position = crystal.position;
        });
        crystals.Remove(crystal.gameObject);
        Destroy(material);
        Destroy(crystal.gameObject);
        End(light);
        var place = count > 1 ? stage.SocketPlace(index) : stage.World.position + Vector3.back;
        // Each one sounds a step higher than the one before.
        int[] steps = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21 };
        SoundPlayer.Play(Sound.SummonOffer, 1, 0, Mathf.Pow(2, (steps[index] - 5) / 12f));
        if (count > 1) stage.LightSocket(index, Look.gate);
        else {
            for (int i = 0; i < SummonStage.Sockets; i++) stage.LightSocket(i, Look.gate);
            stage.Shaking = .4f;
        }
        stage.CorePower = .5f + .7f * (index + 1) / count;
        stage.Burst(place, Look.gate, 26, 3.6f, .7f, .1f);
        StartCoroutine(Wave(place, Look.gate, count > 1 ? 1.8f : 5, .45f));
    }

    // The player holds the button until all rings are locked. Letting go only loses what wasn't locked yet.
    IEnumerator Seal() {
        Hint = "Hold to break the seal";
        float held = 0, idle = 0;
        int locked = 0, all = stage.Wheels;
        stage.Glide = 4;
        while (locked < all) {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            idle = Pressing ? 0 : idle + dt;
            // Nobody has to hold anything: after a while it happens by itself.
            bool going = Pressing || idle > 7;
            if (going && held <= 0) stage.Mood = Look.Of(best >= Rarity.Rare ? Rarity.Rare : Rarity.Common);
            held = going ? held + dt * .52f : Mathf.Max((float)locked / all, held - dt * .4f);
            if (held > .02f) Hint = "";
            if (held >= (locked + 1f) / all) {
                stage.Lock(locked);
                SoundPlayer.Play(Sound.SummonLock, .6f + .1f * locked, 0, .8f + .09f * locked);
                locked++;
                if (locked == 3 && best >= Rarity.SuperRare) TurnInto(Rarity.SuperRare, .45f);
                if (locked == all && best == Rarity.UltraRare && !hiddenGold) TurnInto(Rarity.UltraRare, .9f);
            }
            stage.Charge = held * held * .85f + .15f * held;
            stage.Energy01 = held;
            stage.EyePlace = new Vector3(0, 0, Mathf.Lerp(-13.4f, -11.4f, held));
            stage.EyeWidth = 40 + 5 * held;
            if (going) stage.Shaking = .12f + .42f * held;
            if (held > 0) SoundPlayer.Hold(Sound.SummonCharge, .35f + .65f * held, .7f + .8f * held);
            yield return null;
        }
        // A moment to see the color.
        for (float t = 0; t < .5f; t += Time.deltaTime) {
            stage.Shaking = .6f;
            SoundPlayer.Hold(Sound.SummonCharge, 1, 1.55f + t);
            yield return null;
        }
    }

    // The gate turns out to hold something better.
    void TurnInto(Rarity rarity, float strength) {
        stage.Mood = Look.Of(rarity);
        stage.Flash(strength);
        stage.Shaking = .5f + strength * .6f;
        SoundPlayer.Play(Sound.RevealKnock, 1, 0, rarity == Rarity.UltraRare ? 1.15f : .9f);
        StartCoroutine(Wave(stage.World.position, Look.Of(rarity), 16, .7f));
        stage.Burst(stage.World.position, Look.Of(rarity), 150, 11);
    }

    Color Omen => Look.Of(hiddenGold ? Rarity.SuperRare : best);

    IEnumerator Collapse() {
        // Everything is drawn into one point, and for a moment nothing can be heard.
        SoundPlayer.Play(Sound.SummonInhale);
        stage.Glide = 7;
        yield return Over(.62f, t => {
            float s = Smooth(t);
            stage.Charge = 1 - s;
            stage.CoreSize = Mathf.Lerp(1.15f, .06f, s);
            stage.CorePower = Mathf.Lerp(1.2f, 5, s);
            stage.Darkness = .95f * s;
            stage.EyePlace = new Vector3(0, 0, Mathf.Lerp(-11.4f, -9.4f, s));
            stage.EyeWidth = 45 - 17 * s;
        });
        yield return Over(.16f);

        SoundPlayer.Play(Sound.SummonBurst);
        stage.Flash(1.9f);
        stage.Warp(1.2f);
        stage.Shaking = 1.7f;
        stage.Darkness = .75f;
        stage.Burst(stage.World.position, Omen, 420, 24, 1.3f, .24f);
        stage.Burst(stage.World.position, Color.white, 160, 34, .9f, .16f);
        for (int i = 0; i < 3; i++) StartCoroutine(Wave(stage.World.position + Vector3.back * i, i == 1 ? Color.white : Omen, 26 + 9 * i, .5f + .16f * i));
        stage.GateVisible = false;
        tunnel = true;
        tunnelColor = Omen;
        tunnelLight = 0;
        stage.TunnelVisible = true;
        SoundPlayer.Play(Sound.SummonFly);
        stage.EyeWidth = 74;
        yield return Over(1.2f, t => {
            tunnelLight = Mathf.Min(1, t * 6);
            stage.Shaking = .42f;
            stage.EyeWidth = Mathf.Lerp(74, 58, t);
        });
    }

    // ---------- The cards arrive ----------

    void MakeCard(int index) {
        var card = SummonCard.Create(stage, results[index], championPrefab, makeFace, index, results.Count > 1);
        (card.Home, card.HomeTurn) = SeatOf(index, results.Count);
        card.Seat = card.Home;
        card.SeatTurn = card.HomeTurn;
        // Some of the best cards look a rank lower at first.
        if (card.Result.Rarity == Rarity.UltraRare && (hiddenGold || Random.value < .25f)) card.Light = Rarity.SuperRare;
        card.gameObject.SetActive(false);
        cards.Add(card);
    }

    // Two rows on the inside of a wide curve, or one card in the middle.
    static (Vector3, Quaternion) SeatOf(int index, int count) {
        if (count == 1) return (Vector3.zero, Quaternion.identity);
        int columns = Mathf.CeilToInt(count / 2f);
        float x = (index % columns - (columns - 1) / 2f) * 2.5f, y = index < columns ? 1.9f : -1.9f;
        return (new Vector3(x, y, -x * x * .035f), Quaternion.Euler(0, x * 2.6f, 0));
    }

    void LookAtCards() {
        bool alone = results.Count == 1;
        stage.EyePlace = new Vector3(0, 0, alone ? -8.4f : -13.2f);
        stage.EyeTarget = new Vector3(0, alone ? -.35f : -.3f, 0);
        stage.EyeWidth = 40;
    }

    IEnumerator Arrival() {
        stage.Glide = 4.5f;
        LookAtCards();
        int landed = 0;
        for (int i = 0; i < cards.Count; i++) {
            StartCoroutine(Land(cards[i], () => landed++));
            yield return Over(.1f, t => tunnelLight = Mathf.Min(tunnelLight, 1 - .6f * ((i + t) / cards.Count)));
        }
        while (landed < cards.Count) {
            tunnelLight = Mathf.MoveTowards(tunnelLight, 0, Time.deltaTime * 1.4f);
            yield return null;
        }
    }

    // A comet in the color of the card that becomes the card.
    IEnumerator Land(SummonCard card, Action landed) {
        var color = Look.Of(card.Light);
        var comet = Passing("Comet", SummonStage.Style.Halo, 2.6f);
        var star = Passing("Comet star", SummonStage.Style.Star, 4.2f);
        comet.Color = star.Color = color;
        var from = new Vector3(card.Home.x * 5 + Random.Range(-4f, 4f), card.Home.y * 4 + Random.Range(-3f, 3f), 95);
        float bend = Random.Range(-5f, 5f);
        yield return Over(.58f, t => {
            float ease = 1 - Mathf.Pow(1 - t, 2.2f);
            comet.transform.position = star.transform.position = stage.World.position + Vector3.Lerp(from, card.Home, ease) + new Vector3(bend, bend * .5f) * (Mathf.Sin(ease * Mathf.PI) * .6f);
            comet.Amount = .5f + .8f * t;
            star.Amount = .4f + .9f * t;
        });
        End(comet);
        End(star);
        card.gameObject.SetActive(true);
        card.GlowBoost = 1.6f;
        var place = stage.World.position + card.Home;
        SoundPlayer.Play(Sound.SummonLand, .75f, 0, card.Light switch { Rarity.UltraRare => .78f, Rarity.SuperRare => .9f, _ => 1.05f });
        stage.Shaking = card.Light >= Rarity.SuperRare ? .55f : .3f;
        stage.Burst(place, color, card.Light >= Rarity.SuperRare ? 60 : 22, 5, .7f, .1f);
        StartCoroutine(Wave(place, color, card.Light >= Rarity.SuperRare ? 5.4f : 3.8f, .45f));
        landed();
        yield return Over(.32f, t => {
            card.Size = Mathf.Lerp(1.5f, 1, Out(t));
            card.GlowBoost = 1.6f * (1 - t);
        });
    }

    void BeginCards() {
        tunnel = false;
        stage.TunnelVisible = false;
        stage.GateVisible = false;
        stage.Charge = 0;
        stage.Energy01 = .35f;
        stage.Darkness = .35f;
        stage.Glide = 4.5f;
        stage.Mood = Look.gate;
        LookAtCards();
        Now = Step.Cards;
        Hint = results.Count == 1 ? "Click the card" : "Click the cards one by one";
    }

    // ---------- Turning them over ----------

    // The player clicks on the picture.
    public void Click() {
        if (ShowsPainting) { grand.Hurry = true; return; }
        if (Now != Step.Cards || star || revealingAll) return;
        var card = Under();
        // A single card can't be missed.
        if (!card && results.Count == 1) card = cards[0];
        if (card && !card.Revealed && !card.Busy) StartCoroutine(Reveal(card));
    }

    // The next card that is still face down, for the space bar.
    public void Next() {
        if (ShowsPainting) { grand.Hurry = true; return; }
        if (Now != Step.Cards || star || revealingAll) return;
        var card = cards.FirstOrDefault(c => !c.Revealed && !c.Busy);
        if (card) StartCoroutine(Reveal(card));
    }

    public void RevealAll() { if (CanRevealAll && !star) StartCoroutine(RevealEach()); }

    // The best ones come last.
    IEnumerator RevealEach() {
        revealingAll = true;
        foreach (var card in cards.Where(c => !c.Revealed && !c.Busy).OrderBy(c => c.Result.Rarity).ToList()) {
            if (card.Result.Rarity >= Rarity.SuperRare) yield return Reveal(card);
            else {
                StartCoroutine(Reveal(card));
                yield return Over(card.Result.Rarity == Rarity.Rare ? .24f : .13f);
            }
        }
        revealingAll = false;
    }

    SummonCard Under() => Pointer is { } spot ? cards.Where(c => c.gameObject.activeSelf && c.IsUnder(spot)).OrderBy(c => c.transform.position.z).FirstOrDefault() : null;

    IEnumerator Reveal(SummonCard card) {
        Hint = "";
        card.Busy = true;
        var rarity = card.Result.Rarity;
        if (rarity == Rarity.UltraRare) yield return RevealUltra(card);
        else if (rarity == Rarity.SuperRare) yield return RevealSuper(card);
        else yield return RevealPlain(card);
        card.Revealed = true;
        card.Busy = false;
        card.ShowTag();
        if (Now == Step.Cards && cards.All(c => c.Revealed)) BeginEnd();
    }

    IEnumerator RevealPlain(SummonCard card) {
        bool rare = card.Result.Rarity == Rarity.Rare;
        var color = Look.Of(card.Result.Rarity);
        SoundPlayer.Play(Sound.CardDraw, .8f);
        bool shown = false;
        yield return Over(rare ? .52f : .36f, t => {
            card.Turn = 180 * (1 - Smooth(t));
            card.Lift = Mathf.Sin(t * Mathf.PI) * (rare ? 2 : 1.2f);
            card.GlowBoost = Mathf.Sin(t * Mathf.PI) * (rare ? 1.1f : .5f);
            if (shown || t < .45f) return;
            shown = true;
            SoundPlayer.Play(rare ? Sound.RevealRare : Sound.RevealCommon, 1, 0, Random.Range(.95f, 1.08f));
            stage.Burst(card.Middle, color, rare ? 70 : 20, rare ? 6.5f : 4, .8f, .11f);
            if (rare) StartCoroutine(Wave(card.Middle, color, 5, .5f));
        });
    }

    void Spotlight(SummonCard card) {
        if (star) star.OnTop = false;
        star = card;
        if (card) card.OnTop = true;
        foreach (var other in cards) other.Dimmed = card && other != card;
        stage.Darkness = card ? .8f : .35f;
    }

    IEnumerator RevealSuper(SummonCard card) {
        Spotlight(card);
        var color = Look.Of(Rarity.SuperRare);
        var beam = Passing("Beam", SummonStage.Style.Beam, 1);
        var rays = Passing("Rays", SummonStage.Style.Rays, 9);
        beam.Color = rays.Color = color;
        beam.Amount = rays.Amount = 0;
        void Follow(float amount) {
            beam.transform.position = card.Middle + Vector3.forward * .7f;
            rays.transform.position = card.Middle + Vector3.forward * .8f;
            beam.transform.localScale = new Vector3(3.6f, 17, 1);
            beam.Amount = amount;
            rays.Amount = amount * .9f;
        }
        SoundPlayer.Play(Sound.RevealKnock, .55f, 0, 1.2f);
        var middle = Vector3.Lerp(card.Home, new Vector3(0, 0, card.Home.z), .35f);
        yield return Over(.5f, t => {
            card.Seat = Vector3.Lerp(card.Home, middle, Smooth(t));
            card.Lift = 3.2f * Smooth(t);
            card.Trembling = t;
            Follow(t * t * .8f);
        });
        SoundPlayer.Play(Sound.RevealSuper);
        card.Trembling = 0;
        bool shown = false;
        yield return Over(.62f, t => {
            card.Turn = 180 + 360 - 540 * Out(t);
            card.GlowBoost = 1.4f * (1 - t);
            Follow(.8f + .8f * Mathf.Sin(t * Mathf.PI));
            if (shown || t < .22f) return;
            shown = true;
            stage.Flash(.5f);
            stage.Warp(.45f);
            stage.Shaking = .75f;
            stage.Burst(card.Middle, color, 190, 11, 1.2f, .15f);
            StartCoroutine(Wave(card.Middle, color, 11, .6f));
        });
        yield return Over(.55f, t => Follow(.8f * (1 - .5f * t)));
        card.ShowTag();
        Spotlight(null);
        yield return Over(.32f, t => {
            card.Seat = Vector3.Lerp(middle, card.Home, Smooth(t));
            card.Lift = 3.2f * (1 - Smooth(t));
            Follow(.4f * (1 - t));
        });
        End(beam);
        End(rays);
    }

    IEnumerator RevealUltra(SummonCard card) {
        Spotlight(card);
        bool pretends = card.Light != Rarity.UltraRare;
        var gold = Look.Of(Rarity.UltraRare);
        var center = new Vector3(0, .1f, results.Count == 1 ? -1.2f : -4.6f);
        var cracks = Passing("Cracks", SummonStage.Style.Crack, 4.6f, true);
        var rays = Passing("Rays", SummonStage.Style.Rays, 13);
        cracks.Color = rays.Color = Look.Of(card.Light);
        cracks.Amount = rays.Amount = 0;
        void Follow() {
            if (cracks.transform) cracks.transform.position = card.Middle + Vector3.back * .25f;
            rays.transform.position = card.Middle + Vector3.forward * .9f;
        }
        SoundPlayer.Play(Sound.SummonFly, .5f);
        yield return Over(.55f, t => {
            card.Seat = Vector3.Lerp(card.Home, center, Smooth(t));
            card.SeatTurn = Quaternion.Slerp(card.HomeTurn, Quaternion.identity, Smooth(t));
            rays.Amount = .5f * t;
            Follow();
        });
        for (int i = 0; i < 3; i++) {
            // The second knock breaks the disguise.
            if (i == 1 && pretends) {
                card.Light = Rarity.UltraRare;
                cracks.Color = rays.Color = gold;
                stage.Flash(.8f);
                stage.Warp(.5f);
                stage.Burst(card.Middle, gold, 160, 10);
                StartCoroutine(Wave(card.Middle, gold, 12, .6f));
            }
            stage.Mood = Look.Of(card.Light);
            SoundPlayer.Play(Sound.RevealKnock, .8f + .1f * i, 0, .82f + .14f * i);
            stage.Shaking = .45f + .25f * i;
            stage.Burst(card.Middle, Look.Of(card.Light), 40 + 30 * i, 6 + 2 * i, .8f, .12f);
            float before = i / 3f, after = (i + 1) / 3f;
            yield return Over(Knock, t => {
                cracks.Amount = Mathf.Lerp(before, after, Out(Mathf.Min(1, t * 2.4f)));
                rays.Amount = .5f + .35f * i + .3f * (1 - t);
                card.Trembling = (1 - t) * (.6f + .3f * i);
                card.Size = 1 + .07f * (1 - t) * (i + 1);
                Follow();
            });
        }
        SoundPlayer.Play(Sound.SummonInhale, .7f, 0, 1.25f);
        yield return Over(.42f, t => {
            card.Trembling = t;
            card.Turn = 180 + 26 * Mathf.Sin(t * 30) * t;
            card.Size = 1 - .12f * t;
            rays.Amount = 1.2f + 1.6f * t;
            card.GlowBoost = 2.5f * t;
            Follow();
        });
        SoundPlayer.Play(Sound.SummonBurst, .7f, 0, 1.1f);
        stage.Flash(1.5f);
        stage.Warp(1);
        stage.Shaking = 1.2f;
        End(cracks);
        yield return grand.Play(card.Result.Card, !revealingAll);

        // The card itself, turning around once.
        SoundPlayer.Play(Sound.RevealSuper, .8f, 0, .9f);
        stage.Mood = Look.gate;
        stage.Burst(card.Middle, gold, 150, 9, 1.2f, .14f);
        StartCoroutine(Wave(card.Middle, gold, 10, .6f));
        card.Trembling = 0;
        yield return Over(.7f, t => {
            card.Turn = 180 + 360 - 540 * Out(t);
            card.Size = Mathf.Lerp(.7f, 1, Out(t));
            card.GlowBoost = 1.6f * (1 - t);
            rays.Amount = 1.4f - .6f * t;
            Follow();
        });
        card.ShowTag();
        yield return Over(.45f, t => Follow());
        Spotlight(null);
        yield return Over(.4f, t => {
            card.Seat = Vector3.Lerp(center, card.Home, Smooth(t));
            card.SeatTurn = Quaternion.Slerp(Quaternion.identity, card.HomeTurn, Smooth(t));
            rays.Amount = .8f * (1 - t);
            Follow();
        });
        End(rays);
    }

    // ---------- Afterward ----------

    void BeginEnd() {
        Now = Step.Finished;
        revealingAll = false;
        Spotlight(null);
        stage.Mood = Look.gate;
        int fresh = results.Count(r => r.IsNew);
        Hint = results.Count == 1 ? fresh == 1 ? "New in your collection" : Phone.On ? "It became echoes" : "You have this one already, so it became echoes"
            : fresh == results.Count ? "All of them are new" : fresh == 0 ? "All of them became echoes" : Phone.On ? fresh + " new, " + (results.Count - fresh) + " became echoes" : fresh + (fresh == 1 ? " new card, the others became echoes" : " new cards, the others became echoes");
        foreach (var card in cards.Where(c => !c.Result.IsNew)) StartCoroutine(SendEchoes(card, .35f + .12f * cards.IndexOf(card)));
    }

    // Cards the player has already send their echoes to the wallet.
    IEnumerator SendEchoes(SummonCard card, float delay) {
        yield return Over(delay);
        var violet = new Color(.85f, .5f, 1.5f);
        int count = card.Result.Rarity >= Rarity.SuperRare ? 5 : 3, left = card.Result.Echoes;
        for (int i = 0; i < count; i++) {
            int share = i == count - 1 ? left : card.Result.Echoes / count;
            left -= share;
            StartCoroutine(FlyEcho(card, violet, share));
            yield return Over(.06f);
        }
    }

    IEnumerator FlyEcho(SummonCard card, Color color, int echoes) {
        var light = Passing("Echo", SummonStage.Style.Star, 1.5f, true);
        light.Color = color;
        light.Amount = 1.3f;
        var from = card.Middle + Vector3.back * .4f;
        var aside = (Vector3)Random.insideUnitCircle * 2.4f;
        yield return Over(.75f, t => {
            var to = stage.RayFrom(EchoPlace()).GetPoint(7);
            light.transform.position = Vector3.Lerp(from, to, t * t) + aside * Mathf.Sin(t * Mathf.PI);
            light.Size = 1.5f - .8f * t;
        });
        End(light);
        SoundPlayer.Play(Sound.EchoGain, .7f, 0, Random.Range(.9f, 1.15f));
        EchoesArrived?.Invoke(echoes);
    }

    // ---------- Lights ----------

    SummonStage.Light2 Passing(string name, SummonStage.Style style, float size, bool onTop = false) {
        // On top means over the cards.
        var light = stage.AddLight(name, stage.World, style, size, onTop, onTop ? 40 : 1);
        passing.Add(light);
        return light;
    }

    void End(SummonStage.Light2 light) { if (passing.Remove(light)) stage.Remove(light); }

    // A ring of light that runs outward.
    IEnumerator Wave(Vector3 place, Color color, float size, float seconds) {
        var wave = Passing("Wave", SummonStage.Style.Ring, .1f);
        wave.Color = color;
        wave.transform.position = place;
        yield return Over(seconds, t => {
            wave.Size = Mathf.Max(.05f, size * Out(t));
            wave.Amount = 1.4f * (1 - t) * (1 - t);
        });
        End(wave);
    }

    // ---------- Every frame ----------

    void Update() {
        if (Now == Step.Idle) return;
        if (Now != Step.Finished) SoundPlayer.Hush(.4f);
        if (tunnel) stage.SetTunnel(tunnelColor, tunnelLight, 3);

        Point();
    }

    // Finds the card at the pointer.
    public void Point() {
        if (Now == Step.Idle) return;
        var card = Now == Step.Opening || star || revealingAll ? null : Under();
        if (card && card.Busy || Frozen) card = null;
        if (card != Pointed) {
            if (Pointed) Pointed.Hovered = false;
            Pointed = card;
            if (card) {
                card.Hovered = true;
                // Cards that are turned over stay quiet.
                if (!card.Revealed) SoundPlayer.Play(Sound.CardHover, 1, 0, card.Light switch { Rarity.UltraRare => .7f, Rarity.SuperRare => .85f, _ => 1 });
            }
        }
        if (card) card.Lean = card.PlaceOn(Pointer.Value);
    }

    void OnDisable() {
        // Leaving the page in the middle of it. The cards are in the collection already.
        if (Now != Step.Idle && stage) Close();
    }
}
