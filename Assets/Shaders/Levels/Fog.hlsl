// The fog that is everywhere in a level. Every shader that draws something into the level includes this after Core.hlsl
// of the pipeline. It needs no property and no keyword: the view of the level tells all shaders how the fog is.
#ifndef OVERDUE_LEVELS_FOG
#define OVERDUE_LEVELS_FOG

// Red, green and blue, from 0 to 1, and the density for a meter: 0 for no fog.
float4 _OverdueFog;

// A colour as the fog leaves it.
// ahead: how far ahead of the eye it is, in meters along the way the eye looks.
float3 WithFog(float3 color, float ahead)
{
    return lerp(_OverdueFog.rgb, color, exp(-_OverdueFog.a * ahead));
}

#endif
