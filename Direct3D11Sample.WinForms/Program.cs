using Direct3D11Sample.Rendering;
using Direct3D11Sample.WinForms.UI;

namespace Direct3D11Sample.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var scene = new DemoScene();
        using var renderer = scene.CreateRenderer();
        using var window = new MainWindow(scene, renderer);
        Application.Run(window);
    }
}
