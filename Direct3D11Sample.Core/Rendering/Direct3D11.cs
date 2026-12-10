using System.Diagnostics;
using Direct3D11Sample.Interfaces;
using Vortice.Direct2D1;
using Vortice.Direct3D11;
using Vortice.Direct3D11.Debug;
using Vortice.DXGI;
using Vortice.DXGI.Debug;
using Vortice.Mathematics;

namespace Direct3D11Sample.Rendering;

internal sealed class Direct3D11(
    CameraSettings camera, Func<IReadOnlyList<SceneLayer>> getLayers, bool waitForVBlank)
    : IRenderer
{
    private ISwapChainHost host = null!;

    private ID3D11Device1 device = null!;
    private ID3D11DeviceContext1 deviceContext = null!;
    private ID2D1Factory d2dFactory = null!;
    private SwapChainManager viewport = null!;

    private List<ISceneLayer> sceneLayers = [];
    private IReadOnlyList<SceneLayer>? activeLayers;
    private SceneState visibility = null!;
    private Stopwatch? clock;
    private bool disposed;

#if DEBUG
    private ID3D11Debug? debugInterface;
    private DxgiInfoManager? infoManager;
#endif

    public RendererInfo OnInit(ISwapChainHost surface)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (host is not null)
            throw new InvalidOperationException("The renderer has already been initialised.");
        host = surface;

        using IDXGIFactory2 dxgiFactory = DXGI.CreateDXGIFactory1<IDXGIFactory2>();
        d2dFactory = D2D1.D2D1CreateFactory<ID2D1Factory>();

        var deviceResult = DeviceFactory.CreateHardwareDevice();
        device = deviceResult.Device;
        deviceContext = deviceResult.DeviceContext;
#if DEBUG
        if (D3D11.SdkLayersAvailable())
        {
            if (Environment.GetEnvironmentVariable("D3D11_REPORT_LIVE_OBJECTS") == "1")
                debugInterface = device.QueryInterface<ID3D11Debug>();
            if (DXGI.DXGIGetDebugInterface1<IDXGIInfoQueue>(out var queue).Success)
                infoManager = new DxgiInfoManager(queue);
        }
#endif

        viewport = SwapChainManager.Create(device, dxgiFactory, d2dFactory, host);
        UpdateLayers();

        clock = Stopwatch.StartNew();
        return new RendererInfo(deviceResult.AdapterName, deviceResult.FeatureLevel.ToString(), deviceResult.Resolution);
    }

    public void OnRender()
    {
        if (disposed || clock is null)
            return;

        UpdateLayers();
        RenderViewport((float)clock.Elapsed.TotalSeconds);
#if DEBUG
        infoManager?.PrintMessages();
        infoManager?.Set();
#endif
    }

    private void UpdateLayers()
    {
        var layers = getLayers();
        if (ReferenceEquals(activeLayers, layers))
            return;

        var nextVisibility = new SceneState(layers.SelectMany(layer => layer.Commands));
        nextVisibility.ShowAll();

        var nextLayers = new List<ISceneLayer>();
        try
        {
            foreach (var layer in layers.OrderBy(layer => layer.DrawOrder))
                nextLayers.Add(layer.Create(device));
        }
        catch
        {
            ReleaseLayers(nextLayers);
            throw;
        }

        deviceContext.ClearState();
        ReleaseLayers(sceneLayers);
        sceneLayers = nextLayers;
        visibility = nextVisibility;
        activeLayers = layers;
        clock?.Restart();
    }

    private static void ReleaseLayers(List<ISceneLayer> sceneLayers)
    {
        for (int i = sceneLayers.Count - 1; i >= 0; i--)
            sceneLayers[i].Dispose();
        sceneLayers.Clear();
    }

    private void RenderViewport(float time)
    {
        var size = host.PixelSize;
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

        var frame = new SceneFrame(deviceContext, viewport.RenderTarget2D, size, camera, time, IsLeftViewport: true);
        foreach (var layer in sceneLayers)
            layer.Draw(in frame, visibility);

        viewport.Present(waitForVBlank);
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;

        deviceContext?.ClearState();
        viewport?.Dispose();

        ReleaseLayers(sceneLayers);
        d2dFactory?.Dispose();

        deviceContext?.Flush();
        deviceContext?.Dispose();
        device?.Dispose();
#if DEBUG
        // The reporter itself keeps the device alive until the report is complete.
        debugInterface?.ReportLiveDeviceObjects(ReportLiveDeviceObjectFlags.Detail | ReportLiveDeviceObjectFlags.IgnoreInternal);
        debugInterface?.Dispose();
        infoManager?.PrintMessages();
        infoManager?.Dispose();
#endif
    }
}
