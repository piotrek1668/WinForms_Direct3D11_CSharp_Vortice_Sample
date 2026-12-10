using Size = System.Drawing.Size;
using Direct3D11Sample.Interfaces;
using Vortice.Direct3D11;
using Vortice.Mathematics;

namespace Direct3D11Sample.Rendering;

/// <summary>Draws the two geometry examples into regions of one back buffer.</summary>
internal sealed class CombinedGeometry : ISceneLayer
{
    internal static SceneLayer Registration { get; } = new(
        CubeRenderer.Registration.Commands, device => new CombinedGeometry(device));

    private readonly TriangleRenderer triangle;
    private readonly CubeRenderer cube;

    private CombinedGeometry(ID3D11Device1 device)
    {
        triangle = new TriangleRenderer(device);
        try
        {
            cube = new CubeRenderer(device);
        }
        catch
        {
            triangle.Dispose();
            throw;
        }
    }

    public void Draw(in SceneFrame frame, ISceneVisibility visibility)
    {
        var leftWidth = frame.Size.Width / 2;
        var rightWidth = frame.Size.Width - leftWidth;
        var top = frame.Size.Height / 5;
        var height = frame.Size.Height - top * 2;
        if (leftWidth == 0)
            return;

        var triangleSize = Math.Min(leftWidth, height);
        frame.Context.RSSetViewport(new Viewport(
            (leftWidth - triangleSize) / 2f, top + (height - triangleSize) / 2f,
            triangleSize, triangleSize));
        triangle.Draw(in frame, visibility);

        frame.Context.RSSetViewport(new Viewport(leftWidth, top, rightWidth, height));
        var cubeFrame = frame with { Size = new Size(rightWidth, height) };
        cube.Draw(in cubeFrame, visibility);
    }

    public void Dispose()
    {
        cube.Dispose();
        triangle.Dispose();
    }
}
