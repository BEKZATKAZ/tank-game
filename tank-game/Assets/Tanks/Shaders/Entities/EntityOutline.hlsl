float SampleOutlineSide(
    float4 originalColor,
    float2 uv,
    UnityTexture2D mainTex)
{
    float alpha = SAMPLE_TEXTURE2D(
        mainTex.tex,
        mainTex.samplerstate,
        uv
    ).a;

    return originalColor.a - alpha;
}

float SampleUVOutline(float2 uv, float2 width)
{
    float l = step(width.x, uv.x);
    float r = step(width.x, 1 - uv.x);
    float u = step(width.y, uv.y);
    float b = step(width.y, 1 - uv.y);

    return 1 - saturate(l * r * u * b);
}

void EntityOutline_float(
    float3 In,
    float2 UV,
    UnityTexture2D MainTex,
    float2 TexelSize,
    float3 OutlineColor,
    float OutlineWidth,
    out float4 Out)
{
    float4 color = SAMPLE_TEXTURE2D(
        MainTex.tex,
        MainTex.samplerstate,
        UV
    );

    float2 offset = TexelSize * OutlineWidth;
    float uvOutline = SampleUVOutline(UV, offset) * color.a;
    float sideOutline = 0;

    sideOutline = max(sideOutline, SampleOutlineSide(color, UV + float2(offset.x, 0), MainTex));
    sideOutline = max(sideOutline, SampleOutlineSide(color, UV - float2(offset.x, 0), MainTex));
    sideOutline = max(sideOutline, SampleOutlineSide(color, UV + float2(0, offset.y), MainTex));
    sideOutline = max(sideOutline, SampleOutlineSide(color, UV - float2(0, offset.y), MainTex));

    float outline = saturate(max(sideOutline, uvOutline));
    Out = lerp(float4(In, color.a), float4(OutlineColor, 1), outline);
}
