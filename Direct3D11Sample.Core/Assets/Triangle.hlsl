struct PixelInput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR;
};

PixelInput VSMain(float3 position : POSITION, float4 color : COLOR)
{
    PixelInput output;
    output.Position = float4(position, 1.0);
    output.Color = color;
    return output;
}

float4 PSMain(PixelInput input) : SV_TARGET
{
    return input.Color;
}
