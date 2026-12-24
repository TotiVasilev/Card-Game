using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Damage numbers, sparks, slashes and big announcements, drawn above the cards.
// The templates are hidden objects in the scene, so their look can be changed there.
public class BattleEffects : MonoBehaviour {
    public Image sparkTemplate, ringTemplate;
    public Text numberTemplate, bannerTemplate;
    public Image coinTemplate;
    [Tooltip("Sun: you go first. Moon: the opponent goes first.")]
    public Sprite coinSun, coinMoon;

    // Removes every effect still playing. Templates stay because they are inactive.
    public void Clear() {
        StopAllCoroutines();
        foreach (Transform child in transform) if (child.gameObject.activeSelf) Destroy(child.gameObject);
    }

    T Spawn<T>(T template, Vector2 position) where T : Graphic {
        var copy = Instantiate(template, transform);
        copy.gameObject.SetActive(true);
        copy.rectTransform.anchoredPosition = position;
        return copy;
    }

    static Color Fade(Color color, float alpha) { color.a *= alpha; return color; }

    static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

    // Damage. Bigger hits get bigger numbers.
    public void Number(Vector2 position, int amount) =>
        StartCoroutine(SignsRoutine(position, numberTemplate.color, Mathf.Lerp(.85f, 1.5f, amount / 25f), new Sign("-" + amount)));

    // Signs that rise from a card, such as "+5" and a shield.
    public void Signs(Vector2 position, Color color, params Sign[] signs) {
        StartCoroutine(SignsRoutine(position, color, .8f, signs));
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
    public void Ashes(Vector2 position, Vector2 size, Color ember, float seconds) => StartCoroutine(AshesRoutine(position, size, ember, seconds));

    IEnumerator AshesRoutine(Vector2 position, Vector2 size, Color ember, float seconds) {
        const int Count = 60;
        const float Life = .9f;
        var ash = new Color(.62f, .58f, .54f, .75f);
        var flakes = new Image[Count];
        var starts = new Vector2[Count];
        var drifts = new Vector2[Count];
        for (int i = 0; i < Count; i++) {
            starts[i] = position + new Vector2((Random.value - .5f) * size.x, (Random.value - .5f) * size.y);
            drifts[i] = new Vector2(Random.Range(10f, 90f), Random.Range(30f, 130f));
            flakes[i] = Spawn(sparkTemplate, starts[i]);
            flakes[i].rectTransform.sizeDelta = Vector2.one * Random.Range(5f, 15f);
            flakes[i].color = Color.clear;
        }
        for (float time = 0; time < seconds + Life; time += Time.deltaTime) {
            for (int i = 0; i < Count; i++) {
                float t = (time - seconds * i / Count) / Life;
                if (t < 0 || t > 1) { flakes[i].color = Color.clear; continue; }
                flakes[i].rectTransform.anchoredPosition = starts[i] + drifts[i] * t + Vector2.right * (12 * Mathf.Sin(t * 7 + i));
                flakes[i].color = Fade(i % 3 == 0 ? Color.Lerp(Color.white, ember, t * 3) : ash, Mathf.Min(t * 6, 1 - t));
            }
            yield return null;
        }
        foreach (var flake in flakes) Destroy(flake.gameObject);
    }

    // A bolt of light that flies from the source of an effect to the card it changes. It arrives after BeamTime.
    public const float BeamTime = .28f;

    public void Beam(Vector2 from, Vector2 to, Color color) {
        SoundPlayer.Play(Sound.Beam);
        StartCoroutine(BeamRoutine(from, to, color));
    }

    IEnumerator BeamRoutine(Vector2 from, Vector2 to, Color color) {
        var trail = Spawn(sparkTemplate, from);
        var head = Spawn(sparkTemplate, from);
        var line = to - from;
        trail.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        for (float t = 0; t < 1; t += Time.deltaTime / BeamTime) {
            var tip = from + line * (t * t);
            head.rectTransform.anchoredPosition = tip;
            head.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(50, 95, t);
            head.color = Color.Lerp(Color.white, color, .3f);
            trail.rectTransform.anchoredPosition = (from + tip) / 2;
            trail.rectTransform.sizeDelta = new Vector2((tip - from).magnitude * 1.15f, 34);
            trail.color = Fade(color, .85f);
            yield return null;
        }
        Destroy(head.gameObject);
        for (float t = 0; t < 1; t += Time.deltaTime / .2f) {
            trail.color = Fade(color, .85f * (1 - t));
            trail.rectTransform.sizeDelta = new Vector2(line.magnitude * 1.15f, 34 * (1 - t));
            yield return null;
        }
        Destroy(trail.gameObject);
    }

    // Lightning that jumps from the source of an effect to the card it changes. It arrives after BeamTime, like a beam.
    public void Bolt(Vector2 from, Vector2 to, Color color) {
        SoundPlayer.Play(Sound.Lightning);
        StartCoroutine(BoltRoutine(from, to, color));
    }

    IEnumerator BoltRoutine(Vector2 from, Vector2 to, Color color) {
        const int Parts = 9;
        const float Flicker = .055f, After = .22f;
        var glow = new Image[Parts];
        var core = new Image[Parts];
        for (int i = 0; i < Parts; i++) {
            glow[i] = Spawn(sparkTemplate, from);
            core[i] = Spawn(sparkTemplate, from);
        }
        var line = to - from;
        var aside = new Vector2(-line.y, line.x).normalized * Mathf.Min(46, line.magnitude * .16f);
        var points = new Vector2[Parts + 1];
        float next = 0;
        for (float time = 0; time < BeamTime + After; time += Time.deltaTime) {
            if (time >= next) {
                // A new path every few frames makes it crackle.
                next = time + Flicker;
                for (int i = 0; i <= Parts; i++)
                    points[i] = from + line * (i / (float)Parts) + (i == 0 || i == Parts ? Vector2.zero : aside * Random.Range(-1f, 1f));
            }
            float reach = Mathf.Clamp01(time / BeamTime) * Parts, fade = 1 - Mathf.Clamp01((time - BeamTime) / After);
            for (int i = 0; i < Parts; i++) {
                bool lit = i < reach;
                Stretch(glow[i], points[i], points[i + 1], 40, lit ? Fade(color, .8f * fade) : Color.clear);
                Stretch(core[i], points[i], points[i + 1], 13, lit ? Fade(Color.white, fade) : Color.clear);
            }
            yield return null;
        }
        foreach (var part in glow) Destroy(part.gameObject);
        foreach (var part in core) Destroy(part.gameObject);
    }

    static void Stretch(Image image, Vector2 from, Vector2 to, float width, Color color) {
        var line = to - from;
        image.rectTransform.anchoredPosition = (from + to) / 2;
        image.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        // The spark fades toward its ends, so the parts overlap.
        image.rectTransform.sizeDelta = new Vector2(line.magnitude * 1.9f, width);
        image.color = color;
    }

    // An explosion that reaches the whole table: a flash, a ball of fire and two waves. The first wave arrives after BeamTime.
    public void Blast(Vector2 position, Color color) {
        SoundPlayer.Play(Sound.Blast);
        Burst(position, color, 46, 760);
        StartCoroutine(BlastRoutine(position, color));
    }

    IEnumerator BlastRoutine(Vector2 position, Color color) {
        const int Clouds = 14;
        const float Seconds = 1.05f;
        var flash = Spawn(sparkTemplate, position);
        var waves = new[] { Spawn(ringTemplate, position), Spawn(ringTemplate, position) };
        var clouds = new Image[Clouds];
        var paths = new Vector2[Clouds];
        for (int i = 0; i < Clouds; i++) {
            clouds[i] = Spawn(sparkTemplate, position);
            paths[i] = Quaternion.Euler(0, 0, 360f * i / Clouds + Random.Range(-12f, 12f)) * Vector2.right * Random.Range(70f, 210f);
        }
        var hot = Color.Lerp(color, new Color(1, .95f, .75f), .65f);
        for (float t = 0; t < 1; t += Time.deltaTime / Seconds) {
            flash.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(500, 1500, EaseOut(t));
            flash.color = Fade(Color.Lerp(Color.white, color, t * 3), Mathf.Pow(1 - t, 3));
            for (int i = 0; i < waves.Length; i++) {
                float w = Mathf.Clamp01(t * 1.35f - i * .22f);
                waves[i].rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(40, 1700, EaseOut(w));
                waves[i].color = Fade(color, w <= 0 ? 0 : (1 - w) * .9f);
            }
            for (int i = 0; i < Clouds; i++) {
                clouds[i].rectTransform.anchoredPosition = position + paths[i] * EaseOut(t) + Vector2.up * (40 * t * t);
                clouds[i].rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(90, 300, EaseOut(t));
                clouds[i].color = Fade(Color.Lerp(hot, color * new Color(.55f, .4f, .4f), t * 1.4f), .75f * (1 - t) * Mathf.Min(1, t * 12));
            }
            yield return null;
        }
        Destroy(flash.gameObject);
        foreach (var wave in waves) Destroy(wave.gameObject);
        foreach (var cloud in clouds) Destroy(cloud.gameObject);
    }

    IEnumerator SignsRoutine(Vector2 position, Color color, float size, params Sign[] signs) {
        var row = SignRow.Create(numberTemplate, 66);
        row.transform.SetAsLastSibling();
        row.Show(color, signs);
        for (float t = 0; t < 1; t += Time.deltaTime / 1.1f) {
            float pop = t < .15f ? Mathf.Lerp(.3f, 1.35f, t / .15f) : Mathf.Lerp(1.35f, 1, (t - .15f) / .15f);
            row.Rect.localScale = Vector3.one * (pop * size);
            row.Rect.anchoredPosition = position + Vector2.up * (55 * EaseOut(t));
            row.Alpha = Mathf.Clamp01((1 - t) * 3);
            yield return null;
        }
        Destroy(row.gameObject);
    }

    // A flash, a cut across the card and flying sparks.
    public void Hit(Vector2 position, Vector2 direction, Color color) {
        StartCoroutine(SlashRoutine(position, direction, color));
        Burst(position, color, 16, 260);
    }

    IEnumerator SlashRoutine(Vector2 position, Vector2 direction, Color color) {
        var flash = Spawn(sparkTemplate, position);
        var slash = Spawn(sparkTemplate, position);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 55;
        slash.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        for (float t = 0; t < 1; t += Time.deltaTime / .28f) {
            flash.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(120, 300, EaseOut(t));
            flash.color = Fade(Color.Lerp(Color.white, color, t), (1 - t) * .9f);
            slash.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(60, 380, EaseOut(t)), Mathf.Lerp(46, 4, t));
            slash.color = Fade(Color.Lerp(Color.white, color, t * .6f), 1 - t * t);
            yield return null;
        }
        Destroy(flash.gameObject);
        Destroy(slash.gameObject);
    }

    // Sparks fly out while a ring spreads. Used for hits, defeats and reaching the final form.
    public void Burst(Vector2 position, Color color, int count, float speed) =>
        StartCoroutine(BurstRoutine(position, color, count, speed));

    IEnumerator BurstRoutine(Vector2 position, Color color, int count, float speed) {
        var ring = Spawn(ringTemplate, position);
        var sparks = new Image[count];
        var velocities = new Vector2[count];
        for (int i = 0; i < count; i++) {
            sparks[i] = Spawn(sparkTemplate, position);
            sparks[i].rectTransform.sizeDelta = Vector2.one * Random.Range(10f, 30f);
            velocities[i] = Random.insideUnitCircle.normalized * (speed * Random.Range(.35f, 1.2f));
        }
        for (float t = 0; t < 1; t += Time.deltaTime / .75f) {
            ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(50, speed * 1.3f, EaseOut(t));
            ring.color = Fade(color, (1 - t) * (1 - t));
            for (int i = 0; i < count; i++) {
                sparks[i].rectTransform.anchoredPosition = position + velocities[i] * EaseOut(t) + Vector2.down * (50 * t * t);
                sparks[i].rectTransform.localScale = Vector3.one * (1 - t * .7f);
                sparks[i].color = Fade(Color.Lerp(Color.white, color, t * 3), 1 - t * t);
            }
            yield return null;
        }
        Destroy(ring.gameObject);
        foreach (var spark in sparks) Destroy(spark.gameObject);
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

    // Big words that sweep across the middle of the table.
    public void Banner(string words, Color color) => StartCoroutine(BannerRoutine(words, color));

    IEnumerator BannerRoutine(string words, Color color) {
        var center = bannerTemplate.rectTransform.anchoredPosition;
        var streak = Spawn(sparkTemplate, center);
        var text = Spawn(bannerTemplate, center);
        text.text = words;
        for (float t = 0; t < 1; t += Time.deltaTime / 1.15f) {
            float enter = EaseOut(Mathf.Clamp01(t / .25f)), leave = Mathf.Clamp01((t - .75f) / .25f);
            var offset = Vector2.right * (Mathf.Lerp(-420, 0, enter) + leave * leave * 420 + (t - .5f) * 30);
            text.rectTransform.anchoredPosition = center + offset;
            text.color = Fade(color, enter * (1 - leave));
            streak.rectTransform.sizeDelta = new Vector2(1500 * enter, 150 * (1 - leave));
            streak.color = Fade(color, .4f * enter * (1 - leave));
            yield return null;
        }
        Destroy(text.gameObject);
        Destroy(streak.gameObject);
    }
}
