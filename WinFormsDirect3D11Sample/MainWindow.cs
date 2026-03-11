using System.ComponentModel;
using Vortice.DXGI;
using Vortice.DXGI.Debug;
using WinFormsDirect3D11Sample.Interfaces;
using Timer = System.Windows.Forms.Timer;

namespace WinFormsDirect3D11Sample;

public partial class MainWindow : Form
{
    #region Fields and Constants

    private Label? labelDevice;
    private Label? labelFeatureLevel;
    private Label? labelResolution;
    private Control? leftControl;
    private Control? rightControl;

    // Injected via factory — MainWindow never news up Direct3D11 directly
    private readonly IRenderer renderer;
    private readonly IDrawTarget drawTarget;

    /// <summary>
    /// Factory delegate called after UI controls are created.
    /// Receives (leftControl, rightControl, labelCallback) and returns
    /// a concrete object implementing both IRenderer and IDrawTarget.
    /// </summary>
    public delegate T RendererFactory<T>(
        Control left,
        Control right,
        Action<string, string, string> labelCallback)
        where T : IRenderer, IDrawTarget;

    private const int LabelWidth = 300;
    private const int LabelHeight = 20;
    private const int Offset = 5;

    #endregion

    #region Constructors and Destructors

    /// <summary>
    /// Creates the main window. The <paramref name="rendererFactory"/> is called
    /// after UI controls exist so Direct3D11 can receive valid window handles.
    /// MainWindow never references Direct3D11 directly — only IRenderer + IDrawTarget.
    /// </summary>
    public MainWindow(RendererFactory<Direct3D11> rendererFactory)
    {
        InitializeComponent();
        InitializeAdditionalControls();     // creates leftControl + rightControl

        // Controls exist now — safe to initialise Direct3D
        var direct3D = rendererFactory(leftControl!, rightControl!, UpdateLabels);
        renderer = direct3D;
        drawTarget = direct3D;

        InitializeTimer();

        this.propertyGrid.SelectedObject = renderer;
    }

    ~MainWindow()
    {
        renderer.Dispose();
    }

    #endregion

    #region Properties

#if DEBUG
    // Instantiated once per access — only used in debug paths, acceptable cost.
    public static DxgiInfoManager? InfoManager
        => new(DXGI.DXGIGetDebugInterface1<IDXGIInfoQueue>());
#endif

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
        leftControl = new Control("Left Control",
            10,
            labelResolution.Bottom + Offset,
            600, 500)
        {
            BackColor = Color.Gray
        };

        rightControl = new Control("Right Control")
        {
            Location = new Point(leftControl.Right + Offset, leftControl.Top),
            Size = leftControl.Size,
            BackColor = Color.Gray
        };

        Controls.Add(labelInformation);
        Controls.Add(labelDevice);
        Controls.Add(labelFeatureLevel);
        Controls.Add(labelResolution);
        Controls.Add(leftControl);
        Controls.Add(rightControl);
    }

    private void InitializeTimer()
    {
        var timer = new Timer { Interval = 20 };
        timer.Tick += Timer_Tick;
        timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        renderer.OnUpdate();
        renderer.OnRender();

#if DEBUG
        InfoManager?.PrintMessages();
        InfoManager?.Set();
#endif
    }

    public void UpdateLabels(string device, string featureLevel, string resolution)
    {
        if (labelDevice != null) labelDevice.Text += device;
        if (labelFeatureLevel != null) labelFeatureLevel.Text += featureLevel;
        if (labelResolution != null) labelResolution.Text += resolution;
    }

    [Obsolete]
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        renderer.Dispose();
    }

    #endregion
}