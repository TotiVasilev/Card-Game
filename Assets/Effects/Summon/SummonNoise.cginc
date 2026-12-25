// Noise and light that the shaders of the summoning gate have in common.
#ifndef SUMMON_NOISE_INCLUDED
#define SUMMON_NOISE_INCLUDED
#include "UnityCG.cginc"

float hash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
float hash3(float3 p) {
    p = frac(p * .3183099 + .1);
    p *= 17;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}
float noise3(float3 x) {
    float3 i = floor(x), f = frac(x);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(hash3(i), hash3(i + float3(1, 0, 0)), f.x), lerp(hash3(i + float3(0, 1, 0)), hash3(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(hash3(i + float3(0, 0, 1)), hash3(i + float3(1, 0, 1)), f.x), lerp(hash3(i + float3(0, 1, 1)), hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm3(float3 p, int steps) {
    float sum = 0, size = .5;
    for (int i = 0; i < steps; i++) { sum += noise3(p) * size; p = p * 2.03 + 11.7; size *= .5; }
    return sum;
}

// What polished metal reflects in the dark hall around the gate: a pale strip above, a colored one below.
float3 surroundings(float3 dir, float3 light) {
    float strip = pow(saturate(1 - abs(dir.y - .42) * 3.2), 3) * 1.5 + pow(saturate(1 - abs(dir.x + .55) * 4.5), 4) * .8;
    float3 cold = float3(.5, .6, .8) * strip;
    float low = pow(saturate(1 - abs(dir.y + .5) * 2.6), 2);
    return cold * .75 + light * low * .5 + float3(.02, .025, .045);
}
#endif
