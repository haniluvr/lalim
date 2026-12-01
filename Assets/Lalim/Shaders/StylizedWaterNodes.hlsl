#include "ShaderApiReflectionSupport.hlsl"

// The stylized sea's maths (Lalim/Stylized Water), exposed as Shader Graph nodes (search "Lalim Water") and
// included by StylizedWater.shader itself, so a graph built from these nodes and the hand-written shader match.
// All pure maths: sample the ripple normal map in the graph (two scrolling samples) and feed the results in.

#ifndef LALIM_STYLIZED_WATER_NODES_INCLUDED
#define LALIM_STYLIZED_WATER_NODES_INCLUDED

/// <funchints>
///     <sg:ProviderKey>Lalim.Water.DepthColor</sg:ProviderKey>
///     <sg:DisplayName>Lalim Water Depth Color</sg:DisplayName>
///     <sg:ReturnDisplayName>Color</sg:ReturnDisplayName>
///     <sg:SearchCategory>Lalim/Water</sg:SearchCategory>
///     <sg:SearchTerms>Lalim, Water, Depth, Shallow, Deep, Ocean</sg:SearchTerms>
/// </funchints>
/// <paramhints name="shallow">
///     <sg:DisplayName>Shallow</sg:DisplayName>
///     <sg:Color />
///     <sg:Default>0.25,0.92,0.85</sg:Default>
/// </paramhints>
/// <paramhints name="deep">
///     <sg:DisplayName>Deep</sg:DisplayName>
///     <sg:Color />
///     <sg:Default>0.02,0.34,0.5</sg:Default>
/// </paramhints>
/// <paramhints name="deepness">
///     <sg:DisplayName>Deepness (0 shallow, 1 deep)</sg:DisplayName>
///     <sg:Range>0, 1</sg:Range>
///     <sg:Default>1</sg:Default>
/// </paramhints>
/// <summary>Shallow to deep water colour, eased so the turquoise hugs whatever it touches.</summary>
UNITY_EXPORT_REFLECTION
float3 LalimWaterDepthColor(float3 shallow, float3 deep, float deepness)
{
    return lerp(shallow, deep, pow(saturate(deepness), 0.6));
}

/// <funchints>
///     <sg:ProviderKey>Lalim.Water.Caustics</sg:ProviderKey>
///     <sg:DisplayName>Lalim Water Caustic Lines</sg:DisplayName>
///     <sg:ReturnDisplayName>Caustic</sg:ReturnDisplayName>
///     <sg:SearchCategory>Lalim/Water</sg:SearchCategory>
///     <sg:SearchTerms>Lalim, Water, Caustic, Lines, Light</sg:SearchTerms>
/// </funchints>
/// <paramhints name="rippleA">
///     <sg:DisplayName>Ripple A (normal xy)</sg:DisplayName>
/// </paramhints>
/// <paramhints name="rippleB">
///     <sg:DisplayName>Ripple B (normal xy)</sg:DisplayName>
/// </paramhints>
/// <paramhints name="sharpness">
///     <sg:DisplayName>Line Thinness</sg:DisplayName>
///     <sg:Range>1, 12</sg:Range>
///     <sg:Default>8</sg:Default>
/// </paramhints>
/// <paramhints name="strength">
///     <sg:DisplayName>Strength</sg:DisplayName>
///     <sg:Range>0, 2</sg:Range>
///     <sg:Default>0.4</sg:Default>
/// </paramhints>
/// <paramhints name="detail">
///     <sg:DisplayName>Detail (1 near, 0 far)</sg:DisplayName>
///     <sg:Range>0, 1</sg:Range>
///     <sg:Default>1</sg:Default>
/// </paramhints>
/// <summary>
/// Thin bright wavy lines where two ripple fields cross. Far off (detail 0) they fade into their own average
/// brightness, so the water's tone doesn't step down with distance.
/// </summary>
UNITY_EXPORT_REFLECTION
float LalimWaterCaustics(float2 rippleA, float2 rippleB, float sharpness, float strength, float detail)
{
    float band = 1.0 - saturate(abs(rippleA.x + rippleB.y) * 1.6);
    return lerp(0.07 * strength, pow(band, sharpness) * strength, saturate(detail));
}

/// <funchints>
///     <sg:ProviderKey>Lalim.Water.ContactFoam</sg:ProviderKey>
///     <sg:DisplayName>Lalim Water Contact Foam</sg:DisplayName>
///     <sg:ReturnDisplayName>Foam</sg:ReturnDisplayName>
///     <sg:SearchCategory>Lalim/Water</sg:SearchCategory>
///     <sg:SearchTerms>Lalim, Water, Foam, Shore, Intersection, Contact</sg:SearchTerms>
/// </funchints>
/// <paramhints name="depthBelow">
///     <sg:DisplayName>Depth Below Surface (m)</sg:DisplayName>
/// </paramhints>
/// <paramhints name="width">
///     <sg:DisplayName>Line Width (m)</sg:DisplayName>
///     <sg:Range>0, 2</sg:Range>
///     <sg:Default>0.3</sg:Default>
/// </paramhints>
/// <paramhints name="breakupNoise">
///     <sg:DisplayName>Breakup Noise (0..1)</sg:DisplayName>
/// </paramhints>
/// <paramhints name="breakup">
///     <sg:DisplayName>Breakup</sg:DisplayName>
///     <sg:Range>0, 1</sg:Range>
///     <sg:Default>0.55</sg:Default>
/// </paramhints>
/// <summary>
/// A thin, ragged line of foam where the water touches something (a hull, a rock): strongest right at the
/// waterline and gone within <c>width</c> metres below it, so a body under the surface isn't painted white.
/// </summary>
UNITY_EXPORT_REFLECTION
float LalimWaterContactFoam(float depthBelow, float width, float breakupNoise, float breakup)
{
    float edge = 1.0 - saturate(depthBelow / max(0.001, width));
    edge *= edge;   // falls off fast: a line, not a band
    return saturate((edge - breakupNoise * breakup) * 3.0);
}

/// <funchints>
///     <sg:ProviderKey>Lalim.Water.SunGlitter</sg:ProviderKey>
///     <sg:DisplayName>Lalim Water Sun Glitter</sg:DisplayName>
///     <sg:ReturnDisplayName>Glitter</sg:ReturnDisplayName>
///     <sg:SearchCategory>Lalim/Water</sg:SearchCategory>
///     <sg:SearchTerms>Lalim, Water, Sun, Glint, Glitter, Specular, Sparkle</sg:SearchTerms>
/// </funchints>
/// <paramhints name="normal">
///     <sg:DisplayName>Normal (world)</sg:DisplayName>
/// </paramhints>
/// <paramhints name="viewDir">
///     <sg:DisplayName>View Direction (world, to camera)</sg:DisplayName>
/// </paramhints>
/// <paramhints name="lightDir">
///     <sg:DisplayName>Light Direction (world, to light)</sg:DisplayName>
/// </paramhints>
/// <paramhints name="sharpness">
///     <sg:DisplayName>Glint Sharpness</sg:DisplayName>
///     <sg:Range>8, 4096</sg:Range>
///     <sg:Default>900</sg:Default>
/// </paramhints>
/// <paramhints name="sheen">
///     <sg:DisplayName>Low Sun Sheen</sg:DisplayName>
///     <sg:Range>0, 2</sg:Range>
///     <sg:Default>0.6</sg:Default>
/// </paramhints>
/// <summary>
/// Sharp sun glints on the ripples, plus a broad sheen along the sun's path that grows as the sun gets low
/// (the morning and evening glitter road on the sea).
/// </summary>
UNITY_EXPORT_REFLECTION
float LalimWaterSunGlitter(float3 normal, float3 viewDir, float3 lightDir, float sharpness, float sheen)
{
    float3 h = normalize(lightDir + viewDir);
    float nh = saturate(dot(normal, h));
    float low = 1.0 - saturate(lightDir.y * 1.6);          // 1 with the sun on the horizon, 0 high up
    return pow(nh, sharpness) + pow(nh, max(4.0, sharpness * 0.04)) * sheen * low;
}

#endif
