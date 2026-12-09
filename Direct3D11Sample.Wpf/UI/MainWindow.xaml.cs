using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Direct3D11Sample.Interfaces;
using Direct3D11Sample.Rendering;

namespace Direct3D11Sample.Wpf.UI;

public partial class MainWindow : Window
{
    private readonly IDrawTarget drawTarget;
    private readonly IRenderer renderer;
    private readonly DispatcherTimer timer;
    private bool initialized;

    public MainWindow()
    {
        InitializeComponent();

        var scene = new DemoScene();
        drawTarget = scene.DrawTarget;
        renderer = scene.CreateRenderer();
        DrawCommands.ItemsSource = drawTarget.Commands;

        timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(20) };
        timer.Tick += RenderFrame;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (initialized)
        {
            return;
        }

        try
        {
            var info = renderer.OnInit(LeftViewport, RightViewport);
            DeviceInfo.Text = $"Device: {info.AdapterName}  |  Feature level: {info.FeatureLevel}  |  Resolution: {info.Resolution}";
            initialized = true;
            timer.Start();
        }
        catch
        {
            renderer.Dispose();
            throw;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        timer.Stop();
        timer.Tick -= RenderFrame;
        renderer.Dispose();
        LeftViewport.Dispose();
        RightViewport.Dispose();
        base.OnClosed(e);
    }

    private void RenderFrame(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
        {
            renderer.OnRender();
        }
    }

    private void DrawCommand_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string command })
        {
            drawTarget.SetDrawObject(command);
        }
    }
}
