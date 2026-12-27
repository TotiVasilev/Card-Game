using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Damage numbers, fire, cuts and big announcements, drawn above the cards.
// The texts and the coin are hidden objects in the scene. The fire, smoke and light come from the Battle Light shader.
public class BattleEffects : MonoBehaviour {
    public Text numberTemplate, bannerTemplate;
    public Image coinTemplate;
    [Tooltip("Sun: you go first. Moon: the opponent goes first.")]
    public Sprite coinSun, coinMoon;

    EffectLayer lights;

    void Start() => lights = EffectLayer.Create(transform);

    // Removes every effect still playing. Templates stay because they are inactive.
    public void Clear() {
        StopAllCoroutines();
        if (lights == null) return;
        lights.Clear();
        foreach (Transform child in transform) if (child.gameObject.activeSelf && child != lights.transform) Destroy(child.gameObject);
    }

    T Spawn<T>(T template, Vector2 position) where T : Graphic {
        var copy = Instantiate(template, transform);
        copy.gameObject.SetActive(true);
        copy.rectTransform.anchoredPosition = position;
        return copy;
    }

    static Color Fade(Color color, float alpha) { color.a *= alpha; return color; }

    static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

    static readonly Color Blood = new Color(.93f, .34f, .24f), Bone = new Color(.97f, .92f, .82f);

    static Vector2 Toward(float degrees, float length) =>
        new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * length;

    // Damage. Bigger hits get bigger numbers.
    public void Number(Vector2 position, int amount) =>
        StartCoroutine(SignsRoutine(position, Blood, Mathf.Lerp(.8f, 1.35f, amount / 25f), new Sign("-" + amount)));

    // Signs that rise from a card, such as "+5" and a shield.
    public void Signs(Vector2 position, Color color, params Sign[] signs) {
        StartCoroutine(SignsRoutine(position, color, .74f, signs));
        foreach (var sign in signs) if (SoundOf(sign) is Sound sound) SoundPlayer.Play(sound);
    }

    // What is shown can be heard as well. Null for signs without a sound.
    static Sound? SoundOf(Sign sign) => sign.Icon switch {
        Icon.Ward => Sound.Ward,
        Icon.Frozen => Sound.Freeze,
        Icon.Poison => Sound.Poison,
        Icon.Health => Sound.Heal,
        // Thick skin that keeps damage away, or more defense.
        Icon.Defense => sign.Text.StartsWith("+") ? Sound.Boost : Sound.Guard,
        Icon.Attack or Icon.ExtraAttack or Icon.DoubleItems => Sound.Boost,
        Icon.Draw or Icon.ReturnItem => Sound.CardDraw,
        _ => null
    };

    // Ash and embers that blow off a card of the given size while it dissolves.
    public void Ashes(Vector2 position, Vector2 size, Color ember, float seconds) {
        for (int i = 0; i < 70; i++) {
            float length = Random.Range(7f, 20f);
            bool glowing = i % 4 == 0;
            lights.Add(new EffectLayer.Particle {
                Shape = glowing ? LightShape.Ember : LightShape.Ash, Along = glowing,
                Position = position + new Vector2((Random.value - .5f) * size.x, (Random.value - .5f) * size.y),
                Velocity = new Vector2(Random.Range(-10f, 70f), Random.Range(10f, 70f)), Pull = new Vector2(Random.Range(10f, 70f), Random.Range(20f, 90f)),
                From = glowing ? new Vector2(34, 4) : new Vector2(length, length * Random.Range(.5f, .9f)), To = Vector2.one * 3,
                Angle = Random.Range(0f, 360f), Turn = Random.Range(-160f, 160f),
                Delay = seconds * i / 70, Life = Random.Range(.8f, 1.4f), Color = ember
            });
        }
        for (int i = 0; i < 5; i++) Smoke(position + new Vector2((Random.value - .5f) * size.x, (Random.value - .5f) * size.y * .7f), 90, 190, ember, .4f, seconds * i / 5, 1.3f, Vector2.up * 45);
    }

    void Smoke(Vector2 position, float from, float to, Color color, float strength, float delay, float life, Vector2 velocity) =>
        lights.Add(new EffectLayer.Particle {
            Shape = LightShape.Smoke, Position = position, Velocity = velocity, Drag = .8f, From = Vector2.one * from, To = Vector2.one * to,
            Angle = Random.Range(0f, 360f), Turn = Random.Range(-12f, 12f), Delay = delay, Life = life, Color = Fade(color, strength)
        });

    // Embers that shoot out, slow down and fall.
    void Embers(Vector2 position, Color color, int count, float speed, float angle = 0, float spread = 180) {
        for (int i = 0; i < count; i++)
            lights.Add(new EffectLayer.Particle {
                Shape = LightShape.Ember, Along = true, Position = position + Random.insideUnitCircle * 12,
                Velocity = Toward(angle + Random.Range(-spread, spread), speed * Random.Range(.5f, 2.6f)), Drag = 3.2f, Pull = Vector2.down * Random.Range(60f, 260f),
                From = new Vector2(Random.Range(26f, 64f), Random.Range(3f, 6.5f)), To = new Vector2(12, 2),
                Life = Random.Range(.45f, 1.05f), Color = color
            });
    }

    void Light(LightShape shape, Vector2 position, Vector2 from, Vector2 to, Color color, float life, float angle = 0, float delay = 0) =>
        lights.Add(new EffectLayer.Particle { Shape = shape, Position = position, From = from, To = to, Color = color, Life = life, Angle = angle, Delay = delay });

    // A stream of light that flies from the source of an effect to the card it changes. It arrives after BeamTime.
    public const float BeamTime = .28f;

    public void Beam(Vector2 from, Vector2 to, Color color) {
        SoundPlayer.Play(Sound.Beam);
        var line = to - from;
        float length = line.magnitude, angle = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
        if (length < 1) return;
        float stream = Mathf.Min(length, 340);
        var way = line / length;
        Light(LightShape.Glow, from, Vector2.one * 190, Vector2.one * 120, color, .35f);
        lights.Add(new EffectLayer.Particle {
            // Its front reaches the card in time, and the tail follows.
            Shape = LightShape.Stream, Position = from, Velocity = way * ((length - stream * .4f) / BeamTime),
            From = new Vector2(stream * .3f, 46), To = new Vector2(stream, 58), Angle = angle, Life = BeamTime + .08f, Color = color
        });
        // It leaves embers on its way.
        int count = Mathf.CeilToInt(length / 32);
        for (int i = 0; i < count; i++) {
            float at = (i + Random.value) / count;
            lights.Add(new EffectLayer.Particle {
                Shape = LightShape.Ember, Along = true, Position = from + line * at + Random.insideUnitCircle * 10,
                Velocity = way * Random.Range(60f, 220f) + Random.insideUnitCircle * 50, Drag = 2, Pull = Vector2.down * 60,
                From = new Vector2(34, 4), To = new Vector2(8, 2), Delay = BeamTime * at, Life = Random.Range(.35f, .75f), Color = color
            });
        }
    }

    // Lightning that jumps from the source of an effect to the card it changes. It arrives after BeamTime, like a beam.
    public void Bolt(Vector2 from, Vector2 to, Color color) {
        SoundPlayer.Play(Sound.Lightning);
        var line = to - from;
        if (line.magnitude < 1) return;
        var size = new Vector2(line.magnitude, Mathf.Min(170, line.magnitude * .55f));
        Light(LightShape.Lightning, (from + to) / 2, size, size, color, BeamTime / .56f, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        Light(LightShape.Glow, from, Vector2.one * 150, Vector2.one * 260, color, .3f);
        Light(LightShape.Glow, to, Vector2.one * 340, Vector2.one * 260, color, .3f, 0, BeamTime);
    }

    // An explosion that reaches the whole table: fire, smoke and two waves of pressure.
    public void Blast(Vector2 position, Color color) {
        SoundPlayer.Play(Sound.Blast);
        for (int i = 0; i < 9; i++) Smoke(position + Toward(i * 40, 60), 260, 620, color, .7f, .06f + i * .02f, Random.Range(1.3f, 1.9f), Toward(i * 40 + Random.Range(-15f, 15f), 190) + Vector2.up * 40);
        Light(LightShape.Wave, position, Vector2.one * 90, Vector2.one * 1900, color, 1.05f);
        for (int i = 0; i < 11; i++) {
            float angle = 360f * i / 11 + Random.Range(-14f, 14f);
            lights.Add(new EffectLayer.Particle {
                Shape = LightShape.Fire, Position = position, Velocity = Toward(angle, Random.Range(260f, 760f)), Drag = 3.4f, Pull = Vector2.up * 60,
                From = Vector2.one * 130, To = Vector2.one * Random.Range(300f, 430f), Angle = Random.Range(0f, 360f), Turn = Random.Range(-30f, 30f),
                Life = Random.Range(.7f, 1.15f), Color = color
            });
        }
        Light(LightShape.Fire, position, Vector2.one * 260, Vector2.one * 560, color, .8f, Random.Range(0f, 360f));
        Light(LightShape.Glow, position, Vector2.one * 1500, Vector2.one * 1900, color, .6f);
        Embers(position, color, 60, 720);
    }

    IEnumerator SignsRoutine(Vector2 position, Color color, float size, params Sign[] signs) {
        var row = SignRow.Create(numberTemplate, 66);
        row.transform.SetAsLastSibling();
        row.Show(color, signs);
        for (float t = 0; t < 1; t += Time.deltaTime / 1.1f) {
            // It lands with weight and then rises slowly.
            float settle = EaseOut(Mathf.Clamp01(t / .16f));
            row.Rect.localScale = Vector3.one * (Mathf.Lerp(1.22f, 1, settle) * size);
            row.Rect.anchoredPosition = position + Vector2.up * (46 * t);
            row.Alpha = Mathf.Min(settle, Mathf.Clamp01((1 - t) * 3));
            yield return null;
        }
        Destroy(row.gameObject);
    }

    // A cut across the card, with fire and embers that fly on in the direction of the attack.
    public void Hit(Vector2 position, Vector2 direction, Color color) {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Smoke(position, 120, 270, color, .5f, .04f, .9f, direction.normalized * 60);
        Light(LightShape.Glow, position, Vector2.one * 360, Vector2.one * 420, color, .3f);
        Light(LightShape.Fire, position, Vector2.one * 110, Vector2.one * 230, color, .5f, Random.Range(0f, 360f));
        Light(LightShape.Cut, position, new Vector2(330, 96), new Vector2(400, 84), color, .5f, angle + 58 + Random.Range(-10f, 10f));
        Embers(position, color, 22, 330, angle, 55);
        Embers(position, color, 8, 160);
    }

    // Two long cuts that cross each other in a flash.
    public void PerfectCut(Vector2 position, Vector2 direction, Color color) {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Light(LightShape.Glow, position, Vector2.one * 760, Vector2.one * 560, color, .55f);
        Light(LightShape.Wave, position, Vector2.one * 70, Vector2.one * 760, color, .7f);
        for (int i = 0; i < 2; i++) {
            float cut = angle + (i == 0 ? 52 : 128);
            Light(LightShape.Cut, position, new Vector2(760, 130), new Vector2(900, 96), Color.Lerp(color, Bone, .45f), .75f, cut, .09f * i);
            Embers(position, color, 20, 520, cut, 9);
            Embers(position, color, 20, 520, cut + 180, 9);
        }
    }

    // Somebody who was only an illusion turns into smoke.
    public void Vanish(Vector2 position, Color color) {
        for (int i = 0; i < 7; i++) Smoke(position + Toward(i * 51, 45), 110, 300, color, .75f, i * .02f, Random.Range(.9f, 1.4f), Toward(i * 51, 70) + Vector2.up * 40);
        Light(LightShape.Glow, position, Vector2.one * 300, Vector2.one * 460, color, .6f);
        Embers(position, color, 16, 220);
    }

    // Fire and embers fly out. Used when an ability takes effect.
    public void Burst(Vector2 position, Color color, int count, float speed) {
        Smoke(position, speed * .45f, speed * .95f, color, .45f, .05f, 1.1f, Vector2.up * 30);
        Light(LightShape.Glow, position, Vector2.one * speed * 1.5f, Vector2.one * speed * 1.7f, color, .55f);
        Light(LightShape.Fire, position, Vector2.one * speed * .4f, Vector2.one * speed * .85f, Fade(color, .8f), .6f, Random.Range(0f, 360f));
        Embers(position, color, count, speed);
    }

    // A quiet light with rising embers, for everything that helps.
    public void Glimmer(Vector2 position, Color color) {
        var ground = position + Vector2.down * 80;
        Light(LightShape.Glow, position, Vector2.one * 300, Vector2.one * 380, color, .8f);
        Light(LightShape.Column, position + Vector2.up * 30, new Vector2(250, 270), new Vector2(270, 300), color, 1.1f);
        for (int i = 0; i < 24; i++)
            lights.Add(new EffectLayer.Particle {
                Shape = LightShape.Ember, Along = true, Position = ground + new Vector2(Random.Range(-85f, 85f), Random.Range(0f, 60f)),
                Velocity = new Vector2(Random.Range(-15f, 15f), Random.Range(40f, 150f)), Drag = .5f, Pull = Vector2.up * Random.Range(20f, 90f),
                From = new Vector2(30, 3.8f), To = new Vector2(16, 2), Delay = Random.value * .35f, Life = Random.Range(.6f, 1.1f), Color = color
            });
    }

    // Light rises around a champion that takes a new form.
    public void Rise(Vector2 position, Vector2 size, Color color, bool final) {
        float strength = final ? 1.35f : 1;
        var ground = position + Vector2.down * (size.y * .5f);
        for (int i = 0; i < 4; i++) Smoke(ground + Vector2.right * ((i - 1.5f) * size.x * .4f), 120, 260 * strength, color, .55f, i * .05f, 1.6f, new Vector2((i - 1.5f) * 50, 40));
        Light(LightShape.Wave, position, Vector2.one * 80, Vector2.one * 620 * strength, color, 1.1f, Random.Range(0f, 360f));
        var column = new Vector2(size.x * 1.7f, size.y * 1.9f) * strength;
        Light(LightShape.Column, ground + Vector2.up * (column.y * .46f), column, column, color, final ? 1.9f : 1.4f);
        Light(LightShape.Glow, position, Vector2.one * 640 * strength, Vector2.one * 760 * strength, color, 1);
        for (int i = 0; i < (final ? 60 : 36); i++)
            lights.Add(new EffectLayer.Particle {
                Shape = LightShape.Ember, Along = true, Position = ground + new Vector2((Random.value - .5f) * size.x * 1.5f, Random.value * 30),
                Velocity = new Vector2(Random.Range(-25f, 25f), Random.Range(60f, 240f)), Drag = .6f, Pull = Vector2.up * Random.Range(40f, 220f),
                From = new Vector2(44, 4.5f), To = new Vector2(20, 2), Delay = Random.value * .7f, Life = Random.Range(.7f, 1.3f), Color = color
            });
    }

    // Tosses a coin that lands on the given side. Wait for it to finish before going on.
    public IEnumerator CoinFlip(bool sun) {
        var center = coinTemplate.rectTransform.anchoredPosition;
        var coin = Spawn(coinTemplate, center);
        const float HalfTurns = 10;
        SoundPlayer.Play(Sound.CoinToss);
        for (float t = 0; t < 1; t += Time.deltaTime / 1.5f) {
            // The coin slows down as it lands. An even number of half turns ends on the side it started with.
            float turn = HalfTurns * (1 - (1 - t) * (1 - t)), width = Mathf.Cos(turn * Mathf.PI);
            coin.sprite = width >= 0 == sun ? coinSun : coinMoon;
            float height = Mathf.Sin(t * Mathf.PI);
            coin.rectTransform.localScale = new Vector3(1, Mathf.Max(.04f, Mathf.Abs(width)), 1) * (1 + .5f * height);
            coin.rectTransform.anchoredPosition = center + Vector2.up * (130 * height);
            yield return null;
        }
        coin.sprite = sun ? coinSun : coinMoon;
        coin.rectTransform.localScale = Vector3.one;
        coin.rectTransform.anchoredPosition = center;
        SoundPlayer.Play(Sound.CoinLand);
        Burst(center, sun ? new Color(1, .8f, .4f) : new Color(.6f, .78f, 1), 24, 360);
        yield return new WaitForSeconds(1);
        for (float t = 0; t < 1; t += Time.deltaTime / .25f) {
            coin.rectTransform.localScale = Vector3.one * (1 - t * t);
            yield return null;
        }
        Destroy(coin.gameObject);
    }

    // Big words in the middle of the table, on a dark band that keeps them readable.
    public void Banner(string words, Color color) => StartCoroutine(BannerRoutine(words, color));

    IEnumerator BannerRoutine(string words, Color color) {
        const float Seconds = 1.35f;
        var center = bannerTemplate.rectTransform.anchoredPosition;
        Light(LightShape.Band, center, new Vector2(1250, 170), new Vector2(1420, 170), color, Seconds);
        var text = Spawn(bannerTemplate, center);
        text.text = words;
        var tone = Color.Lerp(color, Bone, .68f);
        for (float t = 0; t < 1; t += Time.deltaTime / Seconds) {
            text.rectTransform.localScale = Vector3.one * Mathf.Lerp(.9f, .95f, t);
            text.color = Fade(tone, Mathf.Clamp01(t / .16f) * Mathf.Clamp01((1 - t) / .22f));
            yield return null;
        }
        Destroy(text.gameObject);
    }
}
