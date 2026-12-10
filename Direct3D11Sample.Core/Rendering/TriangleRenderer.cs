using Direct3D11Sample.Geometry;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Mathematics;

namespace Direct3D11Sample.Rendering;

internal sealed class TriangleRenderer : ISceneLayer
{
    internal static SceneLayer Registration { get; } = new([], device => new TriangleRenderer(device));

    private readonly ShaderPipeline pipeline;
    private readonly ID3D11Buffer vertexBuffer;

    public TriangleRenderer(ID3D11Device1 device)
    {
        VertexPositionColor[] vertices =
        [
            new(new(0f, 0.65f, 0f), Colors.Red),
            new(new(0.65f, -0.65f, 0f), Colors.Green),
            new(new(-0.65f, -0.65f, 0f), Colors.Blue)
        ];

        pipeline = ShaderPipeline.Create(device, "Triangle.hlsl", VertexPositionColor.InputElements);
        try
        {
            vertexBuffer = device.CreateBuffer(vertices, BindFlags.VertexBuffer);
        }
        catch
        {
            pipeline.Dispose();
            throw;
        }
    }

    public void Draw(in SceneFrame frame, ISceneVisibility visibility)
    {
        var context = frame.Context;
        pipeline.Bind(context);
        context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        context.IASetVertexBuffer(0, vertexBuffer, (uint)VertexPositionColor.SizeInBytes);
        context.Draw(3, 0);
    }

    public void Dispose()
    {
        vertexBuffer.Dispose();
        pipeline.Dispose();
    }
}
