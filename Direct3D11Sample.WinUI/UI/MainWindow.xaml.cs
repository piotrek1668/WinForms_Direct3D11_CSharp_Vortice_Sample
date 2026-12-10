using Direct3D11Sample.Interfaces;
using Direct3D11Sample.Rendering;
using Direct3D11Sample.WinUI.Interop;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace Direct3D11Sample.WinUI.UI;

public sealed partial class MainWindow : Window
{
    private readonly IRenderer renderer;
    private readonly WinUiSwapChainHost host;
    private readonly DispatcherQueueTimer timer;

    public MainWindow()
    {
        InitializeComponent();

        var scene = new DemoScene();
        renderer = scene.CreateRenderer();
        host = new WinUiSwapChainHost(Viewport);
        Examples.ItemsSource = DemoScene.Examples;
        Examples.SelectedIndex = 0;
        Examples.SelectionChanged += (_, _) =>
        {
            scene.SelectExample(Examples.SelectedIndex);
            Description.Text = DemoScene.Descriptions[Examples.SelectedIndex];
        };
        Description.Text = DemoScene.Descriptions[0];

        timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(20);
        timer.Tick += RenderFrame;

        LayoutRoot.Loaded += InitializeRendering;
        Closed += CloseRendering;
    }

    private void InitializeRendering(object sender, RoutedEventArgs e)
    {
        LayoutRoot.Loaded -= InitializeRendering;
        try
        {
            renderer.OnInit(host);
            timer.Start();
        }
        catch
        {
            DisposeRendering();
            throw;
        }
    }

    private void RenderFrame(DispatcherQueueTimer sender, object args)
    {
        if (AppWindow.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Minimized })
        {
            renderer.OnRender();
        }
    }

    private void CloseRendering(object sender, WindowEventArgs args)
    {
        LayoutRoot.Loaded -= InitializeRendering;
        timer.Stop();
        timer.Tick -= RenderFrame;
        DisposeRendering();
    }

    private void DisposeRendering()
    {
        try
        {
            host.Dispose();
        }
        finally
        {
            renderer.Dispose();
        }
    }
}