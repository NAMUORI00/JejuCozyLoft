#ifndef JEJU_SEA_DETAIL_INCLUDED
#define JEJU_SEA_DETAIL_INCLUDED

// Return interpolated height and its two analytic derivatives from the same
// four corners. Filtering each octave separately keeps long swells offshore.
float3 SeaNoise(float2 p)
{
    float2 cell = floor(p), f = frac(p);
    float2 u = f*f*(3-2*f);
    float a = hash21(cell), b = hash21(cell + float2(1,0));
    float c = hash21(cell + float2(0,1)), d = hash21(cell + 1);
    float k = a-b-c+d;
    return float3(a + (b-a)*u.x + (c-a)*u.y + k*u.x*u.y,
                  6*f*(1-f)*(float2(b-a,c-a) + k*u.yx));
}

// Each impact dies inside its own cell, then respawns in a different spot.
// The two interleaved fields below can overlap without a neighbour search.
float2 SeaImpact(float2 uv, float time, float aa)
{
    float2 cell = floor(uv);
    float clock = time + hash21(cell);
    float2 key = cell + fmod(floor(clock),511.0)*float2(3.7,5.1);
    float2 center = .30 + .40*float2(hash21(key+4), hash21(key+19));
    float2 offset = frac(uv) - center;
    float age = frac(clock), radius = length(offset);
    float speed = hash21(key + 6.2);
    float wave = radius - (.182+.071*speed)*age;
    float width = .024 + aa*.30;
    float outer = saturate(1-abs(wave)/width);
    float inner = saturate(1-abs(wave+.052)/width);
    float decay = smoothstep(0,.13,age)*(1-smoothstep(.18,.97,age));
    decay *= (.24+.84*speed) * saturate(.8+dot(offset,float2(1.9,-1.2)));
    return offset/max(.012,radius) * (outer*outer-.54*inner*inner)*decay;
}

float SeaSwell(float2 p, float time)
{
    // Keep phase independent of wetness: even after hours of play a change
    // in the forecast should not teleport the displaced mesh.
    return (.10*sin(dot(p,float2(.06,.28))-time*.8625)
          + .07*cos(dot(p,float2(.14,.18))-time*.6375)) * (1+.26*_Wetness);
}

struct SeaSurface
{
    float3 normal;
    float height;
    float grain;
    float rain;
};

SeaSurface SeaDetail(float2 p, float t, float footprint, float wind)
{
    SeaSurface s;
    float2 dir = float2(.96,.28), side = float2(-.28,.96);
    float2 q = float2(dot(p,dir),dot(p,side));
    float3 a = SeaNoise(p*float2(.14,.46) + t*float2(.18,-.34));
    float3 b = SeaNoise(q*float2(.34,.97) + t*float2(-.24,-.52) + 13.7);
    float3 c = SeaNoise(p*float2(.86,2.1) + t*float2(.38,.65) + 29.3);
    float3 mask = 1-smoothstep(.25,1.1,footprint*float3(.46,.97,2.1));
    float3 weights = float3(.54,.30,.16)*mask;
    s.height = .5 + dot(float3(a.x,b.x,c.x)-.5,weights);
    float2 slope = weights.x*a.yz*float2(.14,.46) + weights.z*c.yz*float2(.86,2.1);
    slope += weights.y*(dir*b.y*.34 + side*b.z*.97);
    float chop = .29 + .22*_Wetness + .14*_RainIntensity + .34*wind;
    slope *= chop;

    float2 swell = .10*cos(dot(p,float2(.06,.28))-t*.8625)*float2(.06,.28)
                 - .07*sin(dot(p,float2(.14,.18))-t*.6375)*float2(.14,.18);
    slope += swell*(1+.26*_Wetness)*(1-smoothstep(.8,5,footprint));

    // Cross-wind corrugations ride the large crests. Rotate the shorter
    // octave again so the two fields do not line up in straight rows.
    float2 fineMask = 1-smoothstep(.22,1.0,footprint*float2(5.2,12.6));
    float2 drift = float2(c.x-.5,b.x-.5);
    float3 d = SeaNoise(q*float2(1.75,5.2)+drift*1.18+t*float2(.61,-1.03));
    float2 r = float2(dot(p,float2(.8,-.6)),dot(p,float2(.6,.8)));
    float3 e = SeaNoise(r*float2(5.1,12.6)+drift*.72+t*float2(-1.12,1.84));
    float2 fine = (.35*dir*d.y+side*d.z)*fineMask.x
                + (.38*float2(.8,-.6)*e.y+float2(.6,.8)*e.z)*fineMask.y*.59;
    slope += fine*(.062+.050*wind+.025*_Wetness)*(.63+.80*a.x);
    // Swell packets crossing the shorter wind waves. Attenuate their
    // contrast before the crests fall below a few pixels.
    float2 bands = float2(dot(p,float2(1.74,5.2)),dot(p,float2(-3.8,8.2)));
    float2 phase = bands + t*float2(-2.26,2.93) + float2(5.7*c.x+3*b.x,4.6*d.x);
    float2 folds = cos(phase) * (1-smoothstep(.04,.31,footprint*float2(1,1.8)));
    slope += (float2(.34,1)*folds.x + float2(-.31,.66)*folds.y)*(.022+.020*wind);
    s.grain = .5 + dot(float2(d.x,e.x)-.5, fineMask*float2(.63,.37)) + .086*folds.x + .052*folds.y;
    // Keep longer bands after the shorter ripples have been filtered out.
    s.grain += (c.x-.5)*mask.z*(1-fineMask.x)*.77;
    s.rain = 0;
    UNITY_BRANCH if (_RainIntensity > .001 && footprint < .052)
    {
        float2 rings = SeaImpact(q*2.75,t*1.71,footprint*2.75);
        float2 secondary = SeaImpact(r*3.92+12.6,t*2.17,footprint*3.92);
        rings = dir*rings.x + side*rings.y
              + .74*(float2(.8,-.6)*secondary.x+float2(.6,.8)*secondary.y);
        rings *= _RainIntensity * (1-smoothstep(.009,.052,footprint));
        slope += .22*rings;
        s.rain = max(0,dot(rings,float2(.48,.86)))+.22*length(rings);
    }
    s.normal = normalize(float3(-slope.x,1,-slope.y));
    return s;
}

// Project an elongated, broken highlight toward each eye, never behind the lamp.
float SeaLight(float2 p, float2 source, float beamWidth, float spread, float falloff, float breakup)
{
    float2 toEye = _WorldSpaceCameraPos.xz-source;
    float2 dir = toEye*rsqrt(max(.0001,dot(toEye,toEye)));
    float2 delta = p-source;
    float along = dot(dir,delta);
    float width = beamWidth + max(0,along)*spread;
    float lateral = dot(float2(-dir.y,dir.x),delta)/width;
    float energy = exp2(-2.3*lateral*lateral-max(0,along)*falloff);
    return energy*smoothstep(-.3,.55,along)*breakup;
}
#endif
