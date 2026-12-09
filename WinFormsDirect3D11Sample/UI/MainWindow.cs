using WinFormsDirect3D11Sample.Interfaces;
using Timer = System.Windows.Forms.Timer;

namespace WinFormsDirect3D11Sample.UI;

public partial class MainWindow : Form
{
    #region Fields and Constants

    private Label? labelDevice;
    private Label? labelFeatureLevel;
    private Label? labelResolution;
    private Control? leftControl;
    private Control? rightControl;

    private readonly Timer timer;
    private readonly IRenderer renderer;
    private readonly IDrawTarget drawTarget;

    private const int LabelWidth = 300;
    private const int LabelHeight = 20;
    private const int Offset = 5;

    #endregion

    #region Constructors and Destructors

    public MainWindow(IRenderer renderer, IDrawTarget drawTarget)
    {
        this.renderer = renderer;
        this.drawTarget = drawTarget;

        InitializeComponent();
        InitializeAdditionalControls();
        components ??= new System.ComponentModel.Container();
        timer = new Timer(components) { Interval = 20 };
        timer.Tick += Timer_Tick;
        propertyGrid.SelectedObject = renderer;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        var info = renderer.OnInit(leftControl!, rightControl!);
        labelDevice!.Text = $"Device: {info.AdapterName}";
        labelFeatureLevel!.Text = $"Feature level: {info.FeatureLevel}";
        labelResolution!.Text = $"Resolution: {info.Resolution}";
        timer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        base.OnFormClosed(e);
    }

    #endregion

    #region Methods

    private void InitializeAdditionalControls()
    {
        // OCP: add new draw commands with 1 line here — no other changes needed
        var toolbar = new DrawToolbar(this, name => drawTarget.SetDrawObject(name));
        toolbar.Register("drawGrid", "Draw grid");
        toolbar.Register("drawLine", "Draw line");
        toolbar.Register("drawCube", "Draw cube");
        toolbar.Register("drawText", "Draw text");
        toolbar.Register("drawAll", "Draw all");

        // --- Info labels ---
        var labelInformation = new Label
        {
            Text = @"Device informations:",
            Size = new Size(LabelWidth, LabelHeight),
            Location = new Point(10, toolbar.Bottom)
        };

        labelDevice = new Label
        {
            Text = @"Device: ",
            Size = new Size(LabelWidth, LabelHeight),
            Location = new Point(10, labelInformation.Bottom + Offset)
        };

        labelFeatureLevel = new Label
        {
            Text = @"Feature level: ",
            Size = new Size(LabelWidth, LabelHeight),
            Location = new Point(10, labelDevice.Bottom + Offset)
        };

        labelResolution = new Label
        {
            Text = @"Resolution: ",
            Size = new Size(LabelWidth, LabelHeight),
            Location = new Point(10, labelFeatureLevel.Bottom + Offset)
        };

        // --- Render controls ---
        var viewports = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            Location = new Point(10, labelResolution.Bottom + Offset),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        viewports.Size = new Size(propertyGrid.Left - viewports.Left - Offset,
            ClientSize.Height - viewports.Top - Offset);
        viewports.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        viewports.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        viewports.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        leftControl = new Control { Dock = DockStyle.Fill, BackColor = Color.Gray };
        rightControl = new Control { Dock = DockStyle.Fill, BackColor = Color.Gray };
        viewports.Controls.Add(leftControl, 0, 0);
        viewports.Controls.Add(rightControl, 1, 0);

        Controls.Add(labelInformation);
        Controls.Add(labelDevice);
        Controls.Add(labelFeatureLevel);
        Controls.Add(labelResolution);
        Controls.Add(viewports);
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (WindowState != FormWindowState.Minimized)
            renderer.OnRender();
    }

    #endregion
}
