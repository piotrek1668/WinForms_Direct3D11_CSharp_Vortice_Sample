using System.Windows;
using System.Windows.Threading;
using Direct3D11Sample.Interfaces;
using Direct3D11Sample.Rendering;

namespace Direct3D11Sample.Wpf.UI;

public partial class MainWindow : Window
{
    private readonly IRenderer renderer;
    private readonly DispatcherTimer frameTimer = new(DispatcherPriority.Render)
    {
        Interval = TimeSpan.FromMilliseconds(15)
    };
    private bool initialized;

    public MainWindow()
    {
        InitializeComponent();

        var scene = new DemoScene();
        renderer = scene.CreateRenderer(waitForVBlank: false);
        Examples.ItemsSource = DemoScene.Examples;
        Examples.SelectedIndex = 0;
        Examples.SelectionChanged += (_, _) =>
        {
            scene.SelectExample(Examples.SelectedIndex);
            Description.Text = DemoScene.Descriptions[Examples.SelectedIndex];
        };
        Description.Text = DemoScene.Descriptions[0];
        frameTimer.Tick += RenderFrame;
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
            renderer.OnInit(Viewport);
            initialized = true;
            frameTimer.Start();
        }
        catch
        {
            renderer.Dispose();
            throw;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        frameTimer.Stop();
        frameTimer.Tick -= RenderFrame;
        renderer.Dispose();
        Viewport.Dispose();
        base.OnClosed(e);
    }

    private void RenderFrame(object? sender, EventArgs e)
    {
        if (IsVisible && WindowState != WindowState.Minimized)
        {
            renderer.OnRender();
        }
    }
}
