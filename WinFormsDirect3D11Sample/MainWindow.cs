using System.ComponentModel;
using Vortice.DXGI;
using Vortice.DXGI.Debug;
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
    private Direct3D11? direct3D;

    private const int LabelWidth = 300;
    private const int LabelHeight = 20;
    private const int Offset = 5;

    #endregion

    #region Constructors and Deconstructors

    public MainWindow()
    {
        InitializeComponent();
        InitializeAdditionalControls();
        InitializeDirect3D();
        InitializeTimer();

        this.propertyGrid.SelectedObject = this.direct3D;
    }

    ~MainWindow()
    {
        direct3D?.Dispose();
    }

    #endregion

    #region Properties

#if DEBUG
    public static DxgiInfoManager? InfoManager => new(DXGI.DXGIGetDebugInterface1<IDXGIInfoQueue>());
#endif

    #endregion

    #region Methods

    private void Button_Click(object? sender, EventArgs e)
    {
        if (sender is Button button)
        {
            direct3D?.SetDrawObject(button.Name);
        }
    }

    private void InitializeAdditionalControls()
    {
        // --- Toolbar (OCP: add new draw commands here with 1 line) ---
        var toolbar = new DrawToolbar(this, name => direct3D?.SetDrawObject(name));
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

    private void InitializeDirect3D()
    {
        try
        {
            direct3D = new Direct3D11(this, leftControl, rightControl);
            direct3D.OnInit();
        }
        finally
        {
#if DEBUG
            InfoManager?.PrintMessages();
            InfoManager?.Set();
#endif
        }

    }

    private void InitializeTimer()
    {
        var timer = new Timer();
        timer.Tick += Timer_Tick;
        timer.Interval = 20;
        timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        direct3D?.OnUpdate();
        direct3D?.OnRender();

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
        direct3D?.Dispose();
    }

    #endregion
}