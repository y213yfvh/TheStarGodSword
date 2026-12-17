// ============================================================================
//  刀光 v6 —— 「一条会呼吸的弧带」
//
//  和 v5 的区别（v5 的画出来是一根均匀的白面条）：
//   1) 弧带被拆成「前缘 → 尾端」的一次扫过：[uTailA, uHeadA]，亮度沿角度衰减（flow），
//      所以尾巴自然消失，而不是整条一样亮。
//   2) 三层色严格分层互斥：芯 / 体 / 晕 的权重加起来 ≤ 1，
//      不会再出现「颜色里已经乘过 band、末尾又乘一次」的爆白。
//   3) 径向剖面：外缘 1.2px 硬边（干净），内缘被两层噪声啃出缺口（破碎）。
//   4) 两端收尖：厚度乘 taper，中段最厚、两头成尖，轮廓是「一弯两尖」。
//   5) 前缘高光：刀尖最后 20% 的角度额外加一点白金，像刚切开的光。
//   6) 残影 3 层：角度滞后 + 半径略内缩 + 更薄，只出现在靠近前缘的一段。
//   7) 刀尖十字星芒：解析四芒星，跟着前缘走。
//   8) 消散：收势阶段用噪声阈值把整条带「蚀」掉，而不是单纯变暗。
//
//  坐标：SpriteBatch 用屏幕像素顶点，顶点着色器乘正交投影（事实 3），
//        片元用 VPOS 取像素坐标（事实 4）。
//  混合：Additive + alpha=1 的非预乘颜色，颜色数值即加法强度（事实 5）。
// ============================================================================

float2 uCenter;      // 旋转中心（手部，屏幕像素）
float  uAim;         // 扫掠区间的中心角（弧度）
float  uHeadA;       // 前缘角（相对 uAim；> uTailA）
float  uTailA;       // 尾端角（相对 uAim）
float  uRadius;      // 刀尖轨迹半径（像素）
float  uThickness;   // 中段半厚（像素）。整条带宽 ≈ 2*uThickness
float  uAlpha;       // 整体不透明度
float  uTime;        // 秒；只用来让噪声缓慢滚动
float  uNoise;       // 内缘破碎强度 0..1
float  uGhost;       // 残影强度 0..1
float  uDissolve;    // 消散阈值 0..1（0 = 完整，1 = 蚀光）
float  uStar;        // 刀尖星芒强度 0..1
float4x4 uWorldViewProjection;

struct VertexShaderInput
{
    float4 Position          : POSITION0;
    float4 Color             : COLOR0;
    float2 TextureCoordinates : TEXCOORD0;
};

struct VertexShaderOutput
{
    float4 Position          : POSITION0;
    float4 Color             : COLOR0;
    float2 TextureCoordinates : TEXCOORD0;
};

VertexShaderOutput SpriteVertexShader(VertexShaderInput input)
{
    VertexShaderOutput output;
    output.Position = mul(input.Position, uWorldViewProjection);
    output.Color = input.Color;
    output.TextureCoordinates = input.TextureCoordinates;
    return output;
}

// 把角度折到 [-π, π]。所有角度都以 uAim 为基准再折，
// 于是扇区跨 ±π 时 a 依然连续（历史坑 2 的解法）。
float wrapPi(float x)
{
    return x - 6.28318530718 * floor((x + 3.14159265359) / 6.28318530718);
}

float hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float vnoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1.0, 0.0)), f.x),
                lerp(hash21(i + float2(0.0, 1.0)), hash21(i + float2(1.0, 1.0)), f.x), f.y);
}

// ----------------------------------------------------------------------------
//  一层弧带
//    a       : 相对中心角的角坐标
//    r       : 到枢轴的距离
//    head/tail: 这一层自己的角度范围（弧度，相对 uAim）
//    rad/halfT: 半径 / 半厚
//    noisePx : 内缘被啃掉的像素数（正值往内吃）
//    gain    : (芯, 体, 晕) 三层亮度预算
//    flowPow : 尾部衰减指数，越大越「只有前缘亮」
// ----------------------------------------------------------------------------
float3 BandLayer(float a, float r, float head, float tail, float rad, float halfT,
                 float noisePx, float3 gain, float flowPow)
{
    float len = max(head - tail, 1e-4);
    float tt  = saturate((a - tail) / len);          // 0 = 尾端，1 = 前缘

    // 两端收尖：尾端 20% 收、前缘 6% 收（前缘更尖，像刀尖），中段最厚
    float tTail = smoothstep(0.0, 0.20, tt);
    float tHead = smoothstep(0.0, 0.06, 1.0 - tt);
    float taper = pow(tTail * tHead, 1.25);

    float half_eff = halfT * taper;

    // 径向剖面：外缘干净（1.2px 抗锯齿），内缘减掉噪声（破碎）
    float mOut = saturate(((rad + half_eff) - r) / 1.2);
    float mIn  = saturate((r - (rad - half_eff) - noisePx * taper) / 1.2);
    float band = mOut * mIn;

    float d = abs(r - rad);

    // 三层互斥：core + body = band，halo 只在带外。
    // 白芯只有 ~2.6px 宽 —— v5 的白芯宽度和整条带一样，那才是「白面条」的真凶。
    float core = saturate((1.30 - d) / 0.90) * band;
    float body = band - core;
    float halo = pow(saturate(1.0 - d / (halfT * 2.4)), 2.2) * (1.0 - band) * taper;

    // 体在半径方向上做一层渐变：外缘（刃口）亮、内缘暗，带才有「厚度」而不是一根线
    float outward = saturate((r - (rad - half_eff)) / max(2.0 * half_eff, 1e-3));
    body *= 0.62 + 0.38 * outward;

    // 尾端衰减：从尾到头 0.40 → 1.0（下限别再压低，否则整条弧只有白芯在发光）
    float flow = 0.40 + 0.60 * pow(tt, flowPow);

    float3 c = float3(1.00, 0.965, 0.90) * (core * gain.x)
             + float3(1.00, 0.82, 0.40) * (body * gain.y)
             + float3(1.00, 0.50, 0.14) * (halo * gain.z);

    // 前缘高光：最后 22% 角度、且只在外半侧补一点白金，不去抬已经到顶的白芯
    c += float3(1.00, 0.95, 0.84) * (band * smoothstep(0.78, 1.0, tt) * smoothstep(0.15, 0.75, outward) * 0.16);

    return c * flow;
}

float4 SlashPS(float4 screenPos : VPOS, float2 uv : TEXCOORD0) : COLOR
{
    float2 p = screenPos.xy - uCenter;
    float r = length(p);

    // 便宜的先判掉：整条带 + 残影 + 光晕都落在 [R - 3.5t, R + 2.6t] 这个环里（星芒也在 R 上），
    // 全屏 quad 上大约 85% 的像素会在这里直接返回，省下四次 BandLayer 的开销。
    if (r > uRadius + uThickness * 2.6 + 2.0 || r < uRadius - uThickness * 3.5 - 2.0)
        return float4(0.0, 0.0, 0.0, 1.0);

    float ang = atan2(p.y, p.x);

    // 以扫掠中心为基准做 wrap → 跨 ±π 不断裂
    float a = wrapPi(ang - uAim);

    // ---- 内缘噪声（用 |a| 取样：左右镜像完全一致，满足「左右对称」）----
    float aa = abs(a);
    //    频率别再往上抬：16/弧度 在 R=88 处周期约 5px；曾经用到 46（周期 ~2px），
    //    结果整条带被啃成「一串珠子」
    float n1 = vnoise(float2(aa * 16.0, r * 0.050 + uTime * 0.9));   // 中频：~5px 的缺口
    float n2 = vnoise(float2(aa * 5.0 + 5.0, uTime * 1.3));          // 低频：~18px 的大块
    float bite = (n1 - 0.5) * 0.85 + (n2 - 0.5) * 0.65;              // 约 -0.75 .. 0.75
    // 用 smoothstep 做「阈值」而不是线性放大：只有噪声强的位置才往内啃出缺口，
    // 线性放大的结果是整条内缘一起起伏 —— 看起来像抖动，不像破碎。
    float notch = smoothstep(0.08, 0.58, bite);
    float noisePx = uNoise * uThickness * (0.10 + 1.30 * notch);

    // ---- 主带 ----
    float3 col = BandLayer(a, r, uHeadA, uTailA, uRadius, uThickness, noisePx,
                           float3(0.92, 0.70, 0.36), 0.95);

    // ---- 残影 3 层：角度滞后 + 半径内缩 + 更薄，每层再淡一档 ----
    float len = max(uHeadA - uTailA, 1e-4);

    float gh1 = uHeadA - len * 0.10;
    col += BandLayer(a, r, gh1, gh1 - len * 0.34, uRadius - 1.1, uThickness * 0.86, 0.0,
                     float3(0.070, 0.085, 0.0), 1.4) * uGhost;

    float gh2 = uHeadA - len * 0.21;
    col += BandLayer(a, r, gh2, gh2 - len * 0.26, uRadius - 2.2, uThickness * 0.72, 0.0,
                     float3(0.045, 0.055, 0.0), 1.5) * uGhost;

    float gh3 = uHeadA - len * 0.33;
    col += BandLayer(a, r, gh3, gh3 - len * 0.20, uRadius - 3.2, uThickness * 0.58, 0.0,
                     float3(0.028, 0.035, 0.0), 1.7) * uGhost;

    // ---- 刀尖十字星芒 ----
    float2 tipDir = float2(cos(uAim + uHeadA), sin(uAim + uHeadA));
    float2 q = p - tipDir * uRadius;
    // 星芒的两条轴相对"切线/径向"各转 45°：直接沿切线的话长芒会和弧带叠在一起，
    // 看上去像一道划痕；转 45° 才是刀尖上蹦出来的一颗星。
    float2 e1 = normalize(float2(-tipDir.y, tipDir.x) + tipDir);
    float2 e2 = normalize(float2(-tipDir.y, tipDir.x) - tipDir);
    float  a1 = dot(q, e1);
    float  a2 = dot(q, e2);
    float  w  = max(uThickness * 0.95, 2.0);
    float  orb  = exp(-(a1 * a1 + a2 * a2) / (w * w * 0.70));
    float  ray1 = exp(-abs(a2) / (w * 0.30)) * exp(-abs(a1) / (w * 2.4));   // 长芒
    float  ray2 = exp(-abs(a1) / (w * 0.28)) * exp(-abs(a2) / (w * 1.4));   // 短芒
    col += float3(1.00, 0.94, 0.80) * ((orb * 0.45 + ray1 * 0.42 + ray2 * 0.26) * uStar);

    // ---- 消散：收势时用噪声阈值把带蚀掉 ----
    float dn = vnoise(float2(aa * 34.0 + 11.0, r * 0.07));
    float dmask = saturate((dn - uDissolve) / 0.20 + 1.0);

    col *= uAlpha * dmask;

    return float4(col, 1.0);
}

technique Technique1
{
    pass SlashPass
    {
        VertexShader = compile vs_3_0 SpriteVertexShader();
        PixelShader  = compile ps_3_0 SlashPS();
    }
}
