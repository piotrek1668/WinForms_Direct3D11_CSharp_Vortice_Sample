using Direct3D11Sample.Interfaces;
using Direct3D11Sample.Rendering;
using Direct3D11Sample.WinUI.Interop;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Direct3D11Sample.WinUI.UI;

public sealed partial class MainWindow : Window
{
    private readonly IRenderer renderer;
    private readonly WinUiSwapChainHost leftHost;
    private readonly WinUiSwapChainHost rightHost;
    private readonly DispatcherQueueTimer timer;

    public MainWindow()
    {
        InitializeComponent();

        var scene = new DemoScene();
        renderer = scene.CreateRenderer();
        leftHost = new WinUiSwapChainHost(LeftViewport);
        rightHost = new WinUiSwapChainHost(RightViewport);

        var drawTarget = scene.DrawTarget;
        foreach (var command in drawTarget.Commands)
        {
            var button = new Button { Content = command.Label };
            button.Click += (_, _) => drawTarget.SetDrawObject(command.Name);
            DrawCommands.Children.Add(button);
        }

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
            var info = renderer.OnInit(leftHost, rightHost);
            DeviceInfo.Text = $"Device: {info.AdapterName}  |  Feature level: {info.FeatureLevel}  |  Resolution: {info.Resolution}";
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
            leftHost.Dispose();
        }
        finally
        {
            try
            {
                rightHost.Dispose();
            }
            finally
            {
                renderer.Dispose();
            }
        }
    }
}
