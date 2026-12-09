using Direct3D11Sample.WinUI.UI;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace Direct3D11Sample.WinUI;

public partial class App : Application
{
    private MainWindow? window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new MainWindow();
        window.AppWindow.Resize(new SizeInt32(1200, 650));
        window.Activate();
    }
}
