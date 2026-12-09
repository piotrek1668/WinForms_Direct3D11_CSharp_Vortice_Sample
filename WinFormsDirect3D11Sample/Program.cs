using WinFormsDirect3D11Sample.Rendering;
using WinFormsDirect3D11Sample.UI;

namespace WinFormsDirect3D11Sample;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var renderer = new Direct3D11();
        using var window = new MainWindow(renderer, renderer);
        Application.Run(window);
    }
}
