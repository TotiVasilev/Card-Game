// What the shaders of the living final forms have in common.
#ifndef FINAL_FORM_INCLUDED
#define FINAL_FORM_INCLUDED
#include "UnityCG.cginc"

sampler2D _MainTex;
float4 _MainTex_TexelSize, _Center;
float4 _Color;
float4 _ColorA, _ColorB, _ColorC;
float _Style, _Strength, _Speed, _Radius;

struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

v2f vert(appdata v) {
    v2f o;
    o.vertex = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    o.color = v.color * _Color;
    return o;
}

float hash(float2 p) {
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float noise(float2 p) {
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
}

float fbm(float2 p) {
    float sum = 0, size = .5;
    for (int i = 0; i < 4; i++) { sum += noise(p) * size; p = p * 2.03 + 17.1; size *= .5; }
    return sum;
}

float2 rotate(float2 p, float a) {
    float s = sin(a), c = cos(a);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

// Small glowing dots that rise and flicker.
float sparks(float2 p, float cells, float rise, float t) {
    p.y -= t * rise;
    p.x += sin(p.y * 5 + t) * .025;
    p *= cells;
    float2 cell = floor(p), local = frac(p) - .5;
    float seed = hash(cell);
    float2 offset = (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .6;
    float d = length(local - offset);
    float radius = lerp(.05, .15, hash(cell + 9.2));
    float dotShape = smoothstep(radius, 0, d) + .25 * smoothstep(radius * 2.5, 0, d);
    return dotShape * step(.55, seed) * (.55 + .45 * sin(t * 4 + seed * 40));
}

// One turning band of rune-like marks.
float runes(float2 p, float radius, float width, float count, float turn) {
    p = rotate(p, turn);
    float r = length(p), a = (atan2(p.y, p.x) / 6.28318 + .5) * count;
    float across = (r - radius) / width;
    float inside = step(abs(across), .5);
    // Each mark is a stem with a few random thin strokes, like a carved letter.
    float2 g = float2(frac(a) - .5, across) * 2;
    float id = floor(a);
    float mark = smoothstep(.2, .06, abs(g.x + .3)) * step(abs(g.y), .75);
    float span = step(-.35, g.x) * step(g.x, .5);
    mark = max(mark, smoothstep(.22, .06, abs(g.y - .6 + g.x * .7)) * span * step(.3, hash(id + 1.3)));
    mark = max(mark, smoothstep(.22, .06, abs(g.y + .1 - g.x * .7)) * span * step(.4, hash(id + 5.9)));
    mark = max(mark, smoothstep(.22, .06, abs(g.y + .6 + g.x * .5)) * span * step(.5, hash(id + 8.2)));
    float edge = smoothstep(.007, 0, abs(abs(r - radius) - width * .75));
    return inside * mark + edge;
}

float ring(float r, float radius, float width) { return smoothstep(width, 0, abs(r - radius)); }
#endif
