using System.Diagnostics;
using Vortice.Direct2D1;
using Vortice.Direct3D11;
using Vortice.Direct3D11.Debug;
using Vortice.DXGI;
using Vortice.DXGI.Debug;
using Vortice.Mathematics;
using WinFormsDirect3D11Sample.Interfaces;

namespace WinFormsDirect3D11Sample.Rendering;

public sealed class Direct3D11(CameraSettings camera, SceneState sceneState) : IRenderer, IDisposable
{
    private Control leftControl = null!;
    private Control rightControl = null!;
    private ID3D11Device1 device = null!;
    private ID3D11DeviceContext1 deviceContext = null!;
    private ID2D1Factory d2dFactory = null!;
    private SwapChainManager leftViewport = null!;
    private SwapChainManager rightViewport = null!;
    private LineRenderer lines = null!;
    private CubeRenderer cubes = null!;
    private TextOverlay text = null!;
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

        text = new TextOverlay();
        lines = new LineRenderer(device);
        cubes = new CubeRenderer(device);

        clock = Stopwatch.StartNew();
        return new RendererInfo(deviceResult.AdapterName, deviceResult.FeatureLevel.ToString(), deviceResult.Resolution);
    }

    public void OnRender()
    {
        if (disposed || clock is null)
            return;

        var time = (float)clock.Elapsed.TotalSeconds;
        RenderViewport(time, rightViewport, rightControl, Colors.YellowGreen, useImageTexture: false);
        RenderViewport(time, leftViewport, leftControl, Colors.Orange, useImageTexture: true);
#if DEBUG
        infoManager?.PrintMessages();
        infoManager?.Set();
#endif
    }

    private void RenderViewport(
        float time,
        SwapChainManager viewport,
        Control control,
        Color4 textBrushColor,
        bool useImageTexture)
    {
        var size = control.ClientSize;
        if (size.Width <= 0 || size.Height <= 0)
            return;

        viewport.Resize(device, deviceContext, d2dFactory, size);
        var aspect = (float)size.Width / size.Height;

        // Clear
        deviceContext.ClearRenderTargetView(viewport.RenderTargetView, Colors.CornflowerBlue);
        deviceContext.ClearDepthStencilView(viewport.DepthStencilView, DepthStencilClearFlags.Depth, 1.0f, 0);

        // Bind
        deviceContext.OMSetRenderTargets(viewport.RenderTargetView, viewport.DepthStencilView);
        deviceContext.RSSetViewport(new Viewport(size.Width, size.Height));
        deviceContext.RSSetScissorRect(size.Width, size.Height);

        if (sceneState.DrawText)
            text.Draw(viewport.RenderTarget2D, size, textBrushColor);
        if (sceneState.DrawGrid || sceneState.DrawLine)
            lines.Draw(deviceContext, camera.GridViewProjection(aspect), sceneState.DrawGrid, sceneState.DrawLine);
        if (sceneState.DrawCube)
            cubes.Draw(deviceContext, camera.CubeViewProjection(aspect), time, useImageTexture);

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

        cubes?.Dispose();
        lines?.Dispose();
        text?.Dispose();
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