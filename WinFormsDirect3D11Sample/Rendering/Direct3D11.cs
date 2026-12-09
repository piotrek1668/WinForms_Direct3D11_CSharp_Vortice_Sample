#nullable disable

using System.ComponentModel;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Direct3D11.Debug;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.DXGI.Debug;
using Vortice.WIC;
using Vortice.Mathematics;
using WinFormsDirect3D11Sample.Geometry;
using WinFormsDirect3D11Sample.Interfaces;
using WinFormsDirect3D11Sample.TextureLoading;
using Color = Vortice.Mathematics.Color;

namespace WinFormsDirect3D11Sample.Rendering;

public unsafe class Direct3D11 : IRenderer, IDrawTarget, IDisposable
{
    #region Fields

    // Set during OnInit() — not available at construction time
    private Control leftControl = null!;
    private Control rightControl = null!;

    private ID3D11Device1 device;
    private ID3D11DeviceContext1 deviceContext;
    private ID2D1Factory d2dFactory;
    private bool disposed;

    private SwapChainManager leftViewport;
    private SwapChainManager rightViewport;

    private ShaderPipeline colorPipeline;
    private ShaderPipeline texturePipeline;

    private ID3D11SamplerState samplerState;
    private ID3D11ShaderResourceView shaderResourceView;

    private IDWriteTextFormat textFormat;
    private const string Text = "DirectWrite & Direct2D";

    private ID3D11Buffer signalBuffer;
    private ID3D11Buffer gridBuffer;
    private ID3D11Buffer vertexBuffer;
    private ID3D11Buffer vertexBuffer2;
    private ID3D11Buffer indexBuffer;
    private ID3D11Buffer indexBuffer2;
    private ID3D11Buffer constantBuffer;
    private ID3D11Buffer constantBuffer2;

    private ID3D11ShaderResourceView textureSrv;
    private ID3D11SamplerState textureSampler;

    private Stopwatch clock;

    private int lineVerticesBufferSize;
    private int signalVerticesBufferSize;

    private float eyeX, eyeY, eyeZ = 2;
    private float atX, atY, atZ;
    private float upX, upY = 1, upZ;

    private readonly SceneState sceneState = new();

#if DEBUG
    private ID3D11Debug debugInterface;
    private DxgiInfoManager infoManager;
#endif

    #endregion

    #region Camera Properties

    [Category("Camera (Eye)"), DisplayName("x")]
    public float EyeX { get => eyeX; set { eyeX = value; Invalidate(); } }

    [Category("Camera (Eye)"), DisplayName("y")]
    public float EyeY { get => eyeY; set { eyeY = value; Invalidate(); } }

    [Category("Camera (Eye)"), DisplayName("z")]
    public float EyeZ { get => eyeZ; set { eyeZ = value; Invalidate(); } }

    [Category("Camera (At)"), DisplayName("x")]
    public float AtX { get => atX; set { atX = value; Invalidate(); } }

    [Category("Camera (At)"), DisplayName("y")]
    public float AtY { get => atY; set { atY = value; Invalidate(); } }

    [Category("Camera (At)"), DisplayName("z")]
    public float AtZ { get => atZ; set { atZ = value; Invalidate(); } }

    [Category("Camera (Up)"), DisplayName("x")]
    public float UpX { get => upX; set { upX = value; Invalidate(); } }

    [Category("Camera (Up)"), DisplayName("y")]
    public float UpY { get => upY; set { upY = value; Invalidate(); } }

    [Category("Camera (Up)"), DisplayName("z")]
    public float UpZ { get => upZ; set { upZ = value; Invalidate(); } }

    private void Invalidate()
    {
        leftControl?.Invalidate();
        rightControl?.Invalidate();
    }

    #endregion

    #region Init

    public RendererInfo OnInit(Control left, Control right)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (leftControl is not null)
            throw new InvalidOperationException("The renderer has already been initialised.");
        leftControl = left;
        rightControl = right;
        using IDXGIFactory2 dxgiFactory = DXGI.CreateDXGIFactory1<IDXGIFactory2>();
        using var writeFactory = DWrite.DWriteCreateFactory<IDWriteFactory>();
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

        // --- DirectWrite text format ---
        textFormat = writeFactory.CreateTextFormat("Arial", 20.0f);
        textFormat.TextAlignment = TextAlignment.Center;
        textFormat.ParagraphAlignment = ParagraphAlignment.Center;

        var signal = MeshUtilities.CreateSignal();
        signalVerticesBufferSize = signal.Vertices.Length;
        signalBuffer = device.CreateBuffer(signal.Vertices, BindFlags.VertexBuffer);

        var grid = MeshUtilities.CreateGrid();
        lineVerticesBufferSize = grid.Vertices.Length;
        gridBuffer = device.CreateBuffer(grid.Vertices, BindFlags.VertexBuffer);

        // --- Shader pipelines (via ShaderPipeline) ---
        colorPipeline = ShaderPipeline.Create(device, "PositionColor.hlsl", VertexPositionColor.InputElements);
        texturePipeline = ShaderPipeline.Create(device, "Cube.hlsl", VertexPositionNormalTexture.InputElements);

        var mesh = MeshUtilities.CreateCube(3.0f);
        vertexBuffer = device.CreateBuffer(mesh.Vertices, BindFlags.VertexBuffer);
        indexBuffer = device.CreateBuffer(mesh.Indices, BindFlags.IndexBuffer);
        constantBuffer = device.CreateConstantBuffer<Matrix4x4>();
        constantBuffer2 = device.CreateConstantBuffer<Matrix4x4>();

        ReadOnlySpan<Color> pixels = stackalloc Color[16]
        {
            new(0xFFFFFFFF), new(0x00000000), new(0xFFFFFFFF), new(0x00000000),
            new(0x00000000), new(0xFFFFFFFF), new(0x00000000), new(0xFFFFFFFF),
            new(0xFFFFFFFF), new(0x00000000), new(0xFFFFFFFF), new(0x00000000),
            new(0x00000000), new(0xFFFFFFFF), new(0x00000000), new(0xFFFFFFFF),
        };
        using var texture2D = device.CreateTexture2D(pixels, Format.R8G8B8A8_UNorm, 4, 4);
        shaderResourceView = device.CreateShaderResourceView(texture2D);
        samplerState = device.CreateSamplerState(SamplerDescription.PointWrap);

        var mesh2 = MeshUtilities.CreateCube(8.0f);
        vertexBuffer2 = device.CreateBuffer(mesh2.Vertices, BindFlags.VertexBuffer);
        indexBuffer2 = device.CreateBuffer(mesh2.Indices, BindFlags.IndexBuffer);

        using var wicFactory = new IWICImagingFactory();
        using var texture = new WicTextureLoader(device, wicFactory).LoadTexture("10points.png");
        textureSrv = device.CreateShaderResourceView(texture);
        textureSampler = device.CreateSamplerState(SamplerDescription.PointWrap);

        clock = Stopwatch.StartNew();
        return new RendererInfo(deviceResult.AdapterName, deviceResult.FeatureLevel.ToString(), deviceResult.Resolution);
    }

    #endregion

    #region Render & Update

    public void OnRender()
    {
        if (disposed || clock is null)
            return;

        var time = (float)clock.Elapsed.TotalSeconds;
        RenderViewport(time, rightViewport, rightControl, Colors.YellowGreen, this.vertexBuffer, this.indexBuffer, this.shaderResourceView, this.samplerState);
        RenderViewport(time, leftViewport, leftControl, Colors.Orange, this.vertexBuffer2, this.indexBuffer2, this.textureSrv, this.textureSampler);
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
        ID3D11Buffer cubeVertexBuffer,
        ID3D11Buffer cubeIndexBuffer,
        ID3D11ShaderResourceView cubeSrv,
        ID3D11SamplerState cubeSampler)
    {
        var size = control.ClientSize;
        if (size.Width <= 0 || size.Height <= 0)
            return;

        viewport.Resize(device, deviceContext, d2dFactory, size);
        UpdateMatrices(time, (float)size.Width / size.Height);

        // Clear
        deviceContext.ClearRenderTargetView(viewport.RenderTargetView, Colors.CornflowerBlue);
        deviceContext.ClearDepthStencilView(viewport.DepthStencilView, DepthStencilClearFlags.Depth, 1.0f, 0);

        // Bind
        deviceContext.OMSetRenderTargets(viewport.RenderTargetView, viewport.DepthStencilView);
        deviceContext.RSSetViewport(new Viewport(size.Width, size.Height));
        deviceContext.RSSetScissorRect(size.Width, size.Height);

        // Direct2D text
        if (sceneState.DrawText)
        {
            viewport.RenderTarget2D.BeginDraw();
            viewport.RenderTarget2D.Clear(Colors.CornflowerBlue);
            using var brush = viewport.RenderTarget2D.CreateSolidColorBrush(textBrushColor);
            var height = size.Height / 5;
            var layoutRect = new Rect(0, height * 4, size.Width, height);
            viewport.RenderTarget2D.DrawText(Text, textFormat, layoutRect, brush);
            viewport.RenderTarget2D.EndDraw().CheckError();
        }

        // Grid
        if (sceneState.DrawGrid)
        {
            colorPipeline.Bind(deviceContext);
            deviceContext.IASetPrimitiveTopology(PrimitiveTopology.LineList);
            deviceContext.IASetVertexBuffer(0, gridBuffer, (uint)VertexPositionColor.SizeInBytes);
            deviceContext.VSSetConstantBuffer(1, constantBuffer2);
            deviceContext.Draw((uint)lineVerticesBufferSize, 0);
        }

        // Signal/line
        if (sceneState.DrawLine)
        {
            colorPipeline.Bind(deviceContext);
            deviceContext.IASetPrimitiveTopology(PrimitiveTopology.LineStrip);
            deviceContext.IASetVertexBuffer(0, signalBuffer, (uint)VertexPositionColor.SizeInBytes);
            deviceContext.VSSetConstantBuffer(1, constantBuffer2);
            deviceContext.Draw((uint)signalVerticesBufferSize, 0);
        }

        // Cube
        if (sceneState.DrawCube)
        {
            texturePipeline.Bind(deviceContext);
            deviceContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
            deviceContext.IASetVertexBuffer(0, cubeVertexBuffer, (uint)VertexPositionNormalTexture.SizeInBytes);
            deviceContext.IASetIndexBuffer(cubeIndexBuffer, Format.R16_UInt, 0);
            deviceContext.VSSetConstantBuffer(0, constantBuffer);
            deviceContext.PSSetShaderResource(0, cubeSrv);
            deviceContext.PSSetSampler(0, cubeSampler);
            deviceContext.DrawIndexed(36, 0, 0);
        }

        viewport.Present();
    }

    private void UpdateMatrices(float time, float aspect)
    {
        if (sceneState.DrawGrid || sceneState.DrawLine)
        {
            var view = Matrix4x4.CreateLookAt(new Vector3(eyeX, eyeY, eyeZ), new Vector3(atX, atY, atZ), new Vector3(upX, upY, upZ));
            var projection = Matrix4x4.CreatePerspectiveFieldOfView((float)Math.PI / 4, aspect, 0.1f, 100);
            var vp = Matrix4x4.Multiply(view, projection);

            MappedSubresource mapped = deviceContext.Map(constantBuffer2, 0, MapMode.WriteDiscard);
            Unsafe.Copy(mapped.DataPointer.ToPointer(), ref vp);
            deviceContext.Unmap(constantBuffer2, 0);
        }

        if (sceneState.DrawCube)
        {
            var world = Matrix4x4.CreateRotationX(time) * Matrix4x4.CreateRotationY(time * 2) * Matrix4x4.CreateRotationZ(time * .7f);
            var view = Matrix4x4.CreateLookAt(new Vector3(0, 0, 25f), Vector3.Zero, new Vector3(upX, upY, upZ));
            var proj = Matrix4x4.CreatePerspectiveFieldOfView((float)Math.PI / 4, aspect, 0.1f, 100);
            var wvp = Matrix4x4.Multiply(world, Matrix4x4.Multiply(view, proj));

            MappedSubresource mapped = deviceContext.Map(constantBuffer, 0, MapMode.WriteDiscard);
            Unsafe.Copy(mapped.DataPointer.ToPointer(), ref wvp);
            deviceContext.Unmap(constantBuffer, 0);
        }
    }

    #endregion

    #region Draw State

    /// <summary>
    /// Delegates draw-state changes to <see cref="SceneState"/>.
    /// Called from MainWindow button clicks.
    /// </summary>
    public void SetDrawObject(string name) => sceneState.SetFromButtonName(name);

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;

        deviceContext?.ClearState();
        leftViewport?.Dispose();
        rightViewport?.Dispose();

        textFormat?.Dispose();
        textureSampler?.Dispose();
        textureSrv?.Dispose();
        samplerState?.Dispose();
        shaderResourceView?.Dispose();

        gridBuffer?.Dispose();
        signalBuffer?.Dispose();
        constantBuffer?.Dispose();
        constantBuffer2?.Dispose();
        vertexBuffer?.Dispose();
        vertexBuffer2?.Dispose();
        indexBuffer?.Dispose();
        indexBuffer2?.Dispose();
        colorPipeline?.Dispose();
        texturePipeline?.Dispose();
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

    #endregion
}