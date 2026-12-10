using Direct3D11Sample.Interfaces;

namespace Direct3D11Sample.Rendering;

/// <summary>Provides the same examples to all three starters.</summary>
public sealed class DemoScene
{
    private static readonly SceneLayer[] Triangle = [TriangleRenderer.Registration];
    private static readonly SceneLayer[] Cube = [CubeRenderer.Registration];
    private static readonly SceneLayer[] TwoDimensional = [TextOverlay.Standalone];
    private static readonly SceneLayer[] Combined = [CombinedGeometry.Registration, TextOverlay.Combined];

    public static IReadOnlyList<string> Examples { get; } =
        Array.AsReadOnly(new[] { "Triangle", "Textured cube", "Direct2D and text", "Combined scene" });

    public static IReadOnlyList<string> Descriptions { get; } =
        Array.AsReadOnly(new[]
        {
            "Three vertices, a vertex shader, and a pixel shader show how a vertex buffer becomes pixels.",
            "A rotating cube introduces index buffers, depth testing, textures, and transformations.",
            "Direct2D draws a panel and DirectWrite draws text directly onto the rendered frame.",
            "A triangle and cube use separate Direct3D viewports. Direct2D draws text over the combined image."
        });

    private IReadOnlyList<SceneLayer> layers = Triangle;

    public void SelectExample(int index)
    {
        layers = index switch
        {
            0 => Triangle,
            1 => Cube,
            2 => TwoDimensional,
            3 => Combined,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
    }

    public IRenderer CreateRenderer(bool waitForVBlank = true)
        => new Direct3D11(new CameraSettings(), () => layers, waitForVBlank);
}
