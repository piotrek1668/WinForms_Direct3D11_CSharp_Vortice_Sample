using WinFormsDirect3D11Sample.Rendering;
using WinFormsDirect3D11Sample.UI;

namespace WinFormsDirect3D11Sample;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var camera = new CameraSettings();
        SceneLayer[] layers = [LineRenderer.Registration, CubeRenderer.Registration, TextOverlay.Registration];
        var scene = new SceneState(layers.SelectMany(layer => layer.Commands));
        using var renderer = new Direct3D11(camera, scene, layers);
        using var window = new MainWindow(renderer, scene, camera);
        Application.Run(window);
    }
}
