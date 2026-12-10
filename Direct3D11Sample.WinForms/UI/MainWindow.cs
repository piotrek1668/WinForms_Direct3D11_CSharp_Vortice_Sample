using Direct3D11Sample.Interfaces;
using Direct3D11Sample.Rendering;
using Timer = System.Windows.Forms.Timer;

namespace Direct3D11Sample.WinForms.UI;

public partial class MainWindow : Form
{
    private static readonly Color WindowBackground = Color.FromArgb(0xF3, 0xF3, 0xF3);

    private readonly Control viewport = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };

    private readonly Timer timer;
    private readonly IRenderer renderer;

    public MainWindow(DemoScene scene, IRenderer renderer)
    {
        this.renderer = renderer;

        InitializeComponent();
        Text = "Direct3D 11 Examples — WinForms";
        BackColor = WindowBackground;
        MinimumSize = new Size(420, 280);

        InitializeContent(scene);

        components ??= new System.ComponentModel.Container();
        timer = new Timer(components) { Interval = 20 };
        timer.Tick += Timer_Tick;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        renderer.OnInit(new WinFormsSwapChainHost(viewport, stretch: true));
        timer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        base.OnFormClosed(e);
    }

    private void InitializeContent(DemoScene scene)
    {
        var examples = new ComboBox
        {
            AccessibleName = "Example",
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 180,
            Margin = new Padding(0, 0, 0, 10)
        };
        examples.Items.AddRange(DemoScene.Examples.ToArray());
        var description = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Margin = new Padding(12, 4, 0, 10),
            TextAlign = ContentAlignment.MiddleLeft
        };
        examples.SelectedIndex = 0;
        examples.SelectedIndexChanged += (_, _) =>
        {
            scene.SelectExample(examples.SelectedIndex);
            description.Text = DemoScene.Descriptions[examples.SelectedIndex];
        };
        description.Text = DemoScene.Descriptions[0];

        var selector = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = false,
            Margin = Padding.Empty
        };
        selector.Controls.Add(examples);
        selector.Controls.Add(description);

        var content = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(selector, 0, 0);
        content.Controls.Add(viewport, 0, 1);
        Controls.Add(content);
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (WindowState != FormWindowState.Minimized)
        {
            renderer.OnRender();
        }
    }
}
