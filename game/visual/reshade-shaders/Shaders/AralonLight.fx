// Pencahayaan layar untuk port Aralon: SSAO, bloom, anti-aliasing, sharpen, grading ringan.
// Hanya aktif saat gameplay. Game menulis kode (8,16,24+brightness) di piksel pojok kiri atas; menu, dialog, dan loading dilewati utuh.
#include "ReShade.fxh"
uniform float AOStrength < ui_type = "slider"; ui_min = 0.0; ui_max = 1.5; > = 0.85;
uniform float AORadius < ui_type = "slider"; ui_min = 0.5; ui_max = 6.0; > = 2.2;
uniform float BloomStrength < ui_type = "slider"; ui_min = 0.0; ui_max = 1.0; > = 0.22;
uniform float Sharpen < ui_type = "slider"; ui_min = 0.0; ui_max = 1.0; > = 0.30;
uniform float Contrast < ui_type = "slider"; ui_min = 0.0; ui_max = 1.0; > = 0.16;
uniform float Vibrance < ui_type = "slider"; ui_min = 0.0; ui_max = 1.0; > = 0.12;
uniform bool ShowAO = false;

// Biaya AO dijaga tetap: di atas ~1300 baris buffer-nya 1/3 resolusi, selain itu 1/2.
#if BUFFER_HEIGHT > 1300
    #define AODIV 3
#else
    #define AODIV 2
#endif
texture DLow { Width = BUFFER_WIDTH / AODIV; Height = BUFFER_HEIGHT / AODIV; Format = R32F; }; sampler sDLow { Texture = DLow; MinFilter = POINT; MagFilter = POINT; MipFilter = POINT; };
texture AoTex { Width = BUFFER_WIDTH / AODIV; Height = BUFFER_HEIGHT / AODIV; Format = RGBA8; };  sampler sAo { Texture = AoTex; };
texture AoTex2 { Width = BUFFER_WIDTH / AODIV; Height = BUFFER_HEIGHT / AODIV; Format = RGBA8; }; sampler sAo2 { Texture = AoTex2; };
texture BlA { Width = BUFFER_WIDTH / 8; Height = BUFFER_HEIGHT / 8; Format = RGBA16F; };  sampler sBlA { Texture = BlA; };
texture BlB { Width = BUFFER_WIDTH / 8; Height = BUFFER_HEIGHT / 8; Format = RGBA16F; };  sampler sBlB { Texture = BlB; };

static const float2 TanF = float2(0.577 * BUFFER_ASPECT_RATIO, 0.577);
// 0 = bukan gameplay; selain itu 1.0 .. 2.0 = brightness dari menu F10 (kanal biru 24 .. 64).
float Active() { float3 m = tex2Dlod(ReShade::BackBuffer, float4(BUFFER_PIXEL_SIZE * 0.5, 0, 0)).rgb * 255.0; return (all(abs(m.rg - float2(8, 16)) < 1.5) && m.b > 22.5 && m.b < 65.5) ? 1.0 + saturate((m.b - 24.0) / 40.0) : 0.0; }
float Z(float2 uv) { return tex2Dlod(sDLow, float4(uv, 0, 0)).r; }
float4 PS_Depth(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target { return ReShade::GetLinearizedDepth(uv) * RESHADE_DEPTH_LINEARIZATION_FAR_PLANE; }
float3 Pos(float2 uv) { float z = Z(uv); return float3((uv * 2.0 - 1.0) * TanF * z, z); }
// 1 di area HUD tetap, supaya bayangan dan glow dunia tidak menempel di ikon.
float Box(float2 uv, float4 r) { float2 a = smoothstep(r.xy - 0.012, r.xy, uv) * (1.0 - smoothstep(r.zw, r.zw + 0.012, uv)); return a.x * a.y; }
// Piksel kode kedua: hijau 32 = HUD ponsel, 16 = HUD ringkas; biru = tinggi layar virtual / 8.
float Hud(float2 uv)
{
    float3 m = tex2Dlod(ReShade::BackBuffer, float4(BUFFER_PIXEL_SIZE * float2(4.5, 0.5), 0, 0)).rgb * 255.0;
    if (m.g > 24.0) return saturate(Box(uv, float4(-1, -1, 0.235, 0.115)) + Box(uv, float4(0.76, -1, 2, 0.095)) + Box(uv, float4(0.27, 0.87, 0.73, 2)) + Box(uv, float4(0.86, 0.86, 0.94, 0.99)));
    float2 p = 1.0 / (max(m.b, 60.0) * 8.0 * float2(BUFFER_ASPECT_RATIO, 1.0));     // satu piksel virtual dalam uv
    return saturate(Box(uv, float4(-1, -1, 152 * p.x, 50 * p.y)) + Box(uv, float4(1 - 190 * p.x, -1, 2, 38 * p.y)) + Box(uv, float4(0.5 - 288 * p.x, 1 - 62 * p.y, 0.5 + 288 * p.x, 2)));
}

float4 PS_AO(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target
{
    float3 p = Pos(uv); if (p.z > 300.0) return 1.0;
    float2 e = BUFFER_PIXEL_SIZE * AODIV;
    float3 r = Pos(uv + float2(e.x, 0)) - p, l = p - Pos(uv - float2(e.x, 0)), d = Pos(uv + float2(0, e.y)) - p, u = p - Pos(uv - float2(0, e.y));
    float3 n = normalize(cross(abs(d.z) < abs(u.z) ? d : u, abs(r.z) < abs(l.z) ? r : l));
    float noise = frac(52.9829189 * frac(dot(floor(vp.xy), float2(0.06711056, 0.00583715)))) * 6.2831853;
    float2 rad = min(AORadius / (p.z * TanF) * 0.5, 0.08); float occ = 0.0;
    [unroll] for (int i = 0; i < 8; i++)
    {
        float a = noise + i * 2.3999632; float2 o; sincos(a, o.y, o.x);
        float3 v = Pos(uv + o * rad * sqrt((i + 0.5) / 8.0)) - p; float d2 = dot(v, v);
        occ += saturate(dot(v, n) / sqrt(d2 + 1e-4) - 0.12) * saturate(1.0 - d2 / (AORadius * AORadius));
    }
    float ao = saturate(1.0 - occ / 8.0 * 4.2);
    return float4(lerp(ao, 1.0, smoothstep(120.0, 300.0, p.z)), saturate(p.z / 300.0), 0, 1);
}
float4 Blur(sampler s, float2 uv, float2 dir)
{
    float2 c = tex2Dlod(s, float4(uv, 0, 0)).rg; float sum = c.x, w = 1.0;
    [unroll] for (int i = -3; i <= 3; i++) { if (i != 0) { float2 t = tex2Dlod(s, float4(uv + dir * i, 0, 0)).rg; float k = saturate(1.0 - abs(t.y - c.y) * 60.0); sum += t.x * k; w += k; } }
    return float4(sum / w, c.y, 0, 1);
}
float4 PS_AOH(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target { return Blur(sAo, uv, float2(BUFFER_RCP_WIDTH * AODIV, 0)); }
float4 PS_AOV(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target { return Blur(sAo2, uv, float2(0, BUFFER_RCP_HEIGHT * AODIV)); }

float4 PS_Bright(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target
{
    float3 c = 0; [unroll] for (int x = 0; x < 2; x++) [unroll] for (int y = 0; y < 2; y++) c += tex2Dlod(ReShade::BackBuffer, float4(uv + (float2(x, y) * 4.0 - 2.0) * BUFFER_PIXEL_SIZE, 0, 0)).rgb;
    c *= 0.25; c *= c; return float4(c * smoothstep(0.30, 0.75, dot(c, float3(0.3, 0.59, 0.11))) * (1.0 - Hud(uv)), 1);
}
float4 Gauss(sampler s, float2 uv, float2 dir)
{
    float4 c = 0; float w = 0; [unroll] for (int i = -6; i <= 6; i++) { float k = exp(-i * i / 14.0); c += tex2Dlod(s, float4(uv + dir * i, 0, 0)) * k; w += k; } return c / w;
}
float4 PS_BlH(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target { return Gauss(sBlA, uv, float2(BUFFER_RCP_WIDTH * 12.0, 0)); }
float4 PS_BlV(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target { return Gauss(sBlB, uv, float2(0, BUFFER_RCP_HEIGHT * 12.0)); }

float3 T(float2 uv) { return tex2Dlod(ReShade::BackBuffer, float4(uv, 0, 0)).rgb; }
float Lu(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }
// Anti-aliasing tepi ala FXAA versi ringan: 4 tap untuk deteksi, 4 tap lagi hanya di tepi. e.w = 1 di tepi (sharpen dimatikan di sana).
float4 Edge(float2 uv, float3 m)
{
    float2 e = BUFFER_PIXEL_SIZE; float lm = Lu(m);
    float nw = Lu(T(uv - e)), ne = Lu(T(uv + float2(e.x, -e.y))), sw = Lu(T(uv + float2(-e.x, e.y))), se = Lu(T(uv + e));
    float lo = min(lm, min(min(nw, ne), min(sw, se))), hi = max(lm, max(max(nw, ne), max(sw, se)));
    [branch] if (hi - lo < max(0.05, hi * 0.14)) return float4(m, 0);
    float2 d = float2((sw + se) - (nw + ne), (nw + sw) - (ne + se)); float red = max((nw + ne + sw + se) * 0.03125, 0.0078);
    d = clamp(d / (min(abs(d.x), abs(d.y)) + red), -6.0, 6.0) * e;
    float3 a = 0.5 * (T(uv - d / 6.0) + T(uv + d / 6.0)), b = a * 0.5 + 0.25 * (T(uv - d * 0.5) + T(uv + d * 0.5)); float lb = Lu(b);
    return float4((lb < lo || lb > hi) ? a : b, 1);
}
float4 PS_Final(float4 vp : SV_Position, float2 uv : TEXCOORD) : SV_Target
{
    if (vp.x < 6.0 && vp.y < 3.0) uv.y = BUFFER_RCP_HEIGHT * 3.5;                     // tutupi piksel kode
    float3 o = T(uv); float act = Active(); if (act < 0.5) return float4(o, 1);
    float2 e = BUFFER_PIXEL_SIZE; float world = 1.0 - Hud(uv); float4 aa = world > 0.5 ? Edge(uv, o) : float4(o, 1); float3 c = aa.rgb;
    float3 a = T(uv + float2(e.x, 0)), b = T(uv - float2(e.x, 0)), f = T(uv + float2(0, e.y)), g = T(uv - float2(0, e.y));
    float3 lo = min(c, min(min(a, b), min(f, g))), hi = max(c, max(max(a, b), max(f, g)));
    c = clamp(c + (c * 4.0 - a - b - f - g) * 0.35 * Sharpen * world * (1.0 - aa.w), lo, hi);
    float ao = lerp(1.0, tex2D(sAo, uv).r, AOStrength * world); if (ShowAO) return float4(ao.xxx, 1);
    float l0 = dot(c, float3(0.3, 0.59, 0.11)); float dark = smoothstep(0.02, 0.22, l0);      // area gelap tidak digelapkan lagi
    c *= lerp(1.0, ao, dark * (1.0 - smoothstep(0.55, 1.0, l0)));
    float3 bl = tex2D(sBlA, uv).rgb * BloomStrength * world; c = 1.0 - (1.0 - c) * (1.0 - saturate(bl));
    c = lerp(c, max(c * c * (3.0 - 2.0 * c), c * (1.0 - 0.35 * dark)), Contrast * smoothstep(0.10, 0.40, l0));
    c = pow(abs(c), 1.0 / act);
    float l = dot(c, float3(0.3, 0.59, 0.11)); float sat = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
    c = lerp(l.xxx, c, 1.0 + Vibrance * (1.0 - sat));
    c *= lerp(float3(0.985, 0.995, 1.02), float3(1.02, 1.0, 0.975), smoothstep(0.1, 0.7, l));
    return float4(saturate(c), 1);
}
technique AralonLight
{
    pass { VertexShader = PostProcessVS; PixelShader = PS_Depth; RenderTarget = DLow; }
    pass { VertexShader = PostProcessVS; PixelShader = PS_AO; RenderTarget = AoTex; }
    pass { VertexShader = PostProcessVS; PixelShader = PS_AOH; RenderTarget = AoTex2; }
    pass { VertexShader = PostProcessVS; PixelShader = PS_AOV; RenderTarget = AoTex; }
    pass { VertexShader = PostProcessVS; PixelShader = PS_Bright; RenderTarget = BlA; }
    pass { VertexShader = PostProcessVS; PixelShader = PS_BlH; RenderTarget = BlB; }
    pass { VertexShader = PostProcessVS; PixelShader = PS_BlV; RenderTarget = BlA; }
    pass { VertexShader = PostProcessVS; PixelShader = PS_Final; }
}
