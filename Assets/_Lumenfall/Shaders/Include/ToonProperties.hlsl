#ifndef LUMENFALL_TOON_PROPERTIES_INCLUDED
#define LUMENFALL_TOON_PROPERTIES_INCLUDED

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D(_EmissionMap);
SAMPLER(sampler_EmissionMap);

CBUFFER_START(UnityPerMaterial)
float4 _BaseColor;
float4 _BaseMap_ST;
float4 _ShadeColor1;
float4 _ShadeColor2;
float4 _GlowColor;
float4 _FlashColor;
float4 _AuraColor;
float4 _DissolveEdgeColor;
float4 _OutlineColor;
float _SurfaceKind;
float _SpecStrength;
float _RimStrength;
float _EmissionStrength;
float _UseEmissionMap;
float _ReceiveShadow;
float _AlphaCutoff;
float _Dissolve;
float _Dither;
float _OutlineWidth;
CBUFFER_END

// Diisi oleh Unity Editor untuk seleksi objek.
int _ObjectId;
int _PassValue;

#endif
