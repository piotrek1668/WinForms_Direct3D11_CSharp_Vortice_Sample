using Direct3D11Sample.Interfaces;

namespace Direct3D11Sample.Rendering;

/// <summary>Provides the sample scene, its controls and the renderer used by each starter.</summary>
public sealed class DemoScene
{
    private readonly SceneLayer[] layers = [LineRenderer.Registration, CubeRenderer.Registration, TextOverlay.Registration];
    private readonly SceneState sceneState;

    public DemoScene()
    {
        sceneState = new SceneState(layers.SelectMany(layer => layer.Commands));
    }

    public CameraSettings Camera { get; } = new();
    public IDrawTarget DrawTarget => sceneState;

    public IRenderer CreateRenderer() => new Direct3D11(Camera, sceneState, layers);
}
