using Direct3D11Sample.Rendering;
using WinFormsDirect3D11Sample.UI;

namespace WinFormsDirect3D11Sample;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var scene = new DemoScene();
        using var renderer = scene.CreateRenderer();
        using var window = new MainWindow(renderer, scene.DrawTarget, scene.Camera);
        Application.Run(window);
    }
}
