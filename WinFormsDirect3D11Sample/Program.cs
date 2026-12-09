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
        var scene = new SceneState();
        using var renderer = new Direct3D11(camera, scene);
        using var window = new MainWindow(renderer, scene, camera);
        Application.Run(window);
    }
}
