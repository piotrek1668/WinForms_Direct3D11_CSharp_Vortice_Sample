using System.Diagnostics;
using Vortice.Direct2D1;
using Vortice.Direct3D11;
using Vortice.Direct3D11.Debug;
using Vortice.DXGI;
using Vortice.DXGI.Debug;
using Vortice.Mathematics;
using WinFormsDirect3D11Sample.Interfaces;

namespace WinFormsDirect3D11Sample.Rendering;

internal sealed class Direct3D11(CameraSettings camera, ISceneVisibility visibility, IReadOnlyList<SceneLayer> layers)
    : IRenderer, IDisposable
{
    private Control leftControl = null!;
    private Control rightControl = null!;
    private ID3D11Device1 device = null!;
    private ID3D11DeviceContext1 deviceContext = null!;
    private ID2D1Factory d2dFactory = null!;
    private SwapChainManager leftViewport = null!;
    private SwapChainManager rightViewport = null!;
    private readonly List<ISceneLayer> sceneLayers = [];
    private Stopwatch? clock;
    private bool disposed;

#if DEBUG
    private ID3D11Debug? debugInterface;
    private DxgiInfoManager? infoManager;
#endif

    public RendererInfo OnInit(Control left, Control right)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (leftControl is not null)
            throw new InvalidOperationException("The renderer has already been initialised.");
        leftControl = left;
        rightControl = right;
        using IDXGIFactory2 dxgiFactory = DXGI.CreateDXGIFactory1<IDXGIFactory2>();
        d2dFactory = D2D1.D2D1CreateFactory<ID2D1Factory>();

        // --- Device (via DeviceFactory) ---
        var deviceResult = DeviceFactory.CreateHardwareDevice();
        device = deviceResult.Device;
        deviceContext = deviceResult.DeviceContext;
#if DEBUG
        if (D3D11.SdkLayersAvailable())
        {
            debugInterface = device.QueryInterface<ID3D11Debug>();
            if (DXGI.DXGIGetDebugInterface1<IDXGIInfoQueue>(out var queue).Success)
                infoManager = new DxgiInfoManager(queue);
        }
#endif

        // --- SwapChains (via SwapChainManager) ---
        leftViewport = SwapChainManager.Create(device, dxgiFactory, d2dFactory, leftControl, stretch: true);
        rightViewport = SwapChainManager.Create(device, dxgiFactory, d2dFactory, rightControl, stretch: false);

        foreach (var layer in layers.OrderBy(layer => layer.DrawOrder))
            sceneLayers.Add(layer.Create(device));

        clock = Stopwatch.StartNew();
        return new RendererInfo(deviceResult.AdapterName, deviceResult.FeatureLevel.ToString(), deviceResult.Resolution);
    }

    public void OnRender()
    {
        if (disposed || clock is null)
            return;

        var time = (float)clock.Elapsed.TotalSeconds;
        RenderViewport(time, rightViewport, rightControl, isLeftViewport: false);
        RenderViewport(time, leftViewport, leftControl, isLeftViewport: true);
#if DEBUG
        infoManager?.PrintMessages();
        infoManager?.Set();
#endif
    }

    private void RenderViewport(
        float time,
        SwapChainManager viewport,
        Control control,
        bool isLeftViewport)
    {
        var size = control.ClientSize;
        if (size.Width <= 0 || size.Height <= 0)
            return;

        viewport.Resize(device, deviceContext, d2dFactory, size);

        // Clear
        deviceContext.ClearRenderTargetView(viewport.RenderTargetView, Colors.CornflowerBlue);
        deviceContext.ClearDepthStencilView(viewport.DepthStencilView, DepthStencilClearFlags.Depth, 1.0f, 0);

        // Bind
        deviceContext.OMSetRenderTargets(viewport.RenderTargetView, viewport.DepthStencilView);
        deviceContext.RSSetViewport(new Viewport(size.Width, size.Height));
        deviceContext.RSSetScissorRect(size.Width, size.Height);

        var frame = new SceneFrame(deviceContext, viewport.RenderTarget2D, size, camera, time, isLeftViewport);
        foreach (var layer in sceneLayers)
            layer.Draw(in frame, visibility);

        viewport.Present();
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;

        deviceContext?.ClearState();
        leftViewport?.Dispose();
        rightViewport?.Dispose();

        for (int i = sceneLayers.Count - 1; i >= 0; i--)
            sceneLayers[i].Dispose();
        sceneLayers.Clear();
        d2dFactory?.Dispose();

        deviceContext?.Flush();
        deviceContext?.Dispose();
#if DEBUG
        debugInterface?.ReportLiveDeviceObjects(ReportLiveDeviceObjectFlags.Summary);
        debugInterface?.Dispose();
        infoManager?.PrintMessages();
        infoManager?.Dispose();
#endif
        device?.Dispose();
    }
}