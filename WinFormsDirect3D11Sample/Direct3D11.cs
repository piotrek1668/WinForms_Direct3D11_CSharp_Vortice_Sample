#nullable disable

using System.ComponentModel;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using Vortice.D3DCompiler;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Direct3D11.Debug;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using Color = Vortice.Mathematics.Color;
using FeatureLevel = Vortice.Direct3D.FeatureLevel;

namespace WinFormsDirect3D11Sample;

internal unsafe class Direct3D11 : IDisposable
{
    #region Fields

    private readonly Control leftControl;
    private readonly Control rightControl;
    private readonly MainWindow mainWindow;

    private ID3D11Device1 device;
    private ID3D11DeviceContext1 deviceContext;
    private FeatureLevel highestSupportedFeatureLevel;

    private SwapChainManager leftViewport;
    private SwapChainManager rightViewport;

    private ID3D11VertexShader vertexShaderPositionColor;
    private ID3D11VertexShader vertexShaderPositionTexture;
    private ID3D11PixelShader pixelShaderPositionColor;
    private ID3D11PixelShader pixelShaderPositionTexture;
    private ID3D11InputLayout inputLayoutPositionColor;
    private ID3D11InputLayout inputLayoutPositionTexture;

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

    private ID3D11Texture2D texture;
    private ID3D11ShaderResourceView textureSrv;
    private ID3D11SamplerState textureSampler;

    private TextureManager textureManager;
    private Stopwatch clock;

    private int lineVerticesBufferSize;
    private int signalVerticesBufferSize;

    private float eyeX, eyeY, eyeZ = 2;
    private float atX, atY, atZ;
    private float upX, upY = 1, upZ;

    private bool drawGrid;
    private bool drawLine;
    private bool drawCube;
    private bool drawText;

#if DEBUG
    private ID3D11Debug debugInterface;
#endif

    #endregion

    #region Constructor

    public Direct3D11(MainWindow form, Control left, Control right)
    {
        mainWindow = form;
        leftControl = left;
        rightControl = right;
    }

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
        leftControl.Invalidate();
        rightControl.Invalidate();
    }

    #endregion

    #region Init

    internal void OnInit()
    {
        using IDXGIFactory2 dxgiFactory = DXGI.CreateDXGIFactory1<IDXGIFactory2>();
        using var writeFactory = DWrite.DWriteCreateFactory<IDWriteFactory>();
        using var d2dFactory = D2D1.D2D1CreateFactory<ID2D1Factory>();

        // --- Device (via DeviceFactory) ---
        var deviceResult = DeviceFactory.CreateHardwareDevice();
        device = deviceResult.Device;
        deviceContext = deviceResult.DeviceContext;
        highestSupportedFeatureLevel = deviceResult.FeatureLevel;
        mainWindow.UpdateLabels(deviceResult.AdapterName, deviceResult.FeatureLevel.ToString(), deviceResult.Resolution);

#if DEBUG
        if (D3D11.SdkLayersAvailable())
            debugInterface = device.QueryInterface<ID3D11Debug>();
#endif

        // --- SwapChains (via SwapChainManager) ---
        leftViewport = SwapChainManager.Create(device, dxgiFactory, d2dFactory, leftControl, stretch: true);
        rightViewport = SwapChainManager.Create(device, dxgiFactory, d2dFactory, rightControl, stretch: false);

        // --- DirectWrite text format ---
        textFormat = writeFactory.CreateTextFormat("Arial", 20.0f);
        textFormat.TextAlignment = TextAlignment.Center;
        textFormat.ParagraphAlignment = ParagraphAlignment.Center;

        // --- Geometry & shader resources (unchanged) ---
        textureManager = new TextureManager(device);

        signalVerticesBufferSize = 10;
        signalBuffer = device.CreateBuffer(MeshUtilities.CreateSignal().Vertices, BindFlags.VertexBuffer);

        lineVerticesBufferSize = 90;
        gridBuffer = device.CreateBuffer(MeshUtilities.CreateGrid().Vertices, BindFlags.VertexBuffer);

        Span<byte> vsColorBytes = CompileBytecode("PositionColor.hlsl", "VSMain", "vs_4_0");
        Span<byte> psColorBytes = CompileBytecode("PositionColor.hlsl", "PSMain", "ps_4_0");
        vertexShaderPositionColor = device.CreateVertexShader(vsColorBytes);
        pixelShaderPositionColor = device.CreatePixelShader(psColorBytes);
        inputLayoutPositionColor = device.CreateInputLayout(VertexPositionColor.InputElements, vsColorBytes);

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
        var texture2D = device.CreateTexture2D(pixels, Format.R8G8B8A8_UNorm, 4, 4);
        shaderResourceView = device.CreateShaderResourceView(texture2D);
        samplerState = device.CreateSamplerState(SamplerDescription.PointWrap);

        Span<byte> vsCubeBytes = CompileBytecode("Cube.hlsl", "VSMain", "vs_4_0");
        Span<byte> psCubeBytes = CompileBytecode("Cube.hlsl", "PSMain", "ps_4_0");
        vertexShaderPositionTexture = device.CreateVertexShader(vsCubeBytes);
        pixelShaderPositionTexture = device.CreatePixelShader(psCubeBytes);
        inputLayoutPositionTexture = device.CreateInputLayout(VertexPositionNormalTexture.InputElements, vsCubeBytes);

        var mesh2 = MeshUtilities.CreateCube(8.0f);
        vertexBuffer2 = device.CreateBuffer(mesh2.Vertices, BindFlags.VertexBuffer);
        indexBuffer2 = device.CreateBuffer(mesh2.Indices, BindFlags.IndexBuffer);

        texture = textureManager.LoadTexture("10points.png");
        textureSrv = device.CreateShaderResourceView(texture);
        textureSampler = device.CreateSamplerState(SamplerDescription.PointWrap);

        clock = Stopwatch.StartNew();
    }

    #endregion

    #region Render & Update

    internal void OnRender()
    {
        if (deviceContext is null || leftViewport is null || rightViewport is null)
            return;

        RenderViewport(rightViewport, rightControl, Colors.YellowGreen, this.vertexBuffer, this.indexBuffer, this.shaderResourceView, this.samplerState);
        RenderViewport(leftViewport, leftControl, Colors.Orange, this.vertexBuffer2, this.indexBuffer2, this.textureSrv, this.textureSampler);
    }

    private void RenderViewport(
        SwapChainManager viewport,
        Control control,
        Color4 textBrushColor,
        ID3D11Buffer cubeVertexBuffer,
        ID3D11Buffer cubeIndexBuffer,
        ID3D11ShaderResourceView cubeSrv,
        ID3D11SamplerState cubeSampler)
    {
        // Clear
        deviceContext.ClearRenderTargetView(viewport.RenderTargetView, Colors.CornflowerBlue);
        deviceContext.ClearDepthStencilView(viewport.DepthStencilView, DepthStencilClearFlags.Depth, 1.0f, 0);

        // Bind
        deviceContext.OMSetRenderTargets(viewport.RenderTargetView, viewport.DepthStencilView);
        deviceContext.RSSetViewport(new Viewport(control.Width, control.Height));
        deviceContext.RSSetScissorRect(control.Width, control.Height);

        // Direct2D text
        if (drawText)
        {
            viewport.RenderTarget2D.BeginDraw();
            viewport.RenderTarget2D.Clear(Colors.CornflowerBlue);
            using var brush = viewport.RenderTarget2D.CreateSolidColorBrush(textBrushColor);
            var height = control.Height / 5;
            var layoutRect = new Rect(0, height * 4, control.Width, height);
            viewport.RenderTarget2D.DrawText(Text, textFormat, layoutRect, brush);
            viewport.RenderTarget2D.EndDraw();
        }

        // Grid
        if (drawGrid)
        {
            deviceContext.IASetPrimitiveTopology(PrimitiveTopology.LineList);
            deviceContext.IASetInputLayout(inputLayoutPositionColor);
            deviceContext.IASetVertexBuffer(0, gridBuffer, (uint)VertexPositionColor.SizeInBytes);
            deviceContext.VSSetShader(vertexShaderPositionColor);
            deviceContext.VSSetConstantBuffer(1, constantBuffer2);
            deviceContext.PSSetShader(pixelShaderPositionColor);
            deviceContext.Draw((uint)(lineVerticesBufferSize * 2), 0);
        }

        // Signal/line
        if (drawLine)
        {
            deviceContext.IASetPrimitiveTopology(PrimitiveTopology.LineStrip);
            deviceContext.IASetInputLayout(inputLayoutPositionColor);
            deviceContext.IASetVertexBuffer(0, signalBuffer, (uint)VertexPositionColor.SizeInBytes);
            deviceContext.VSSetShader(vertexShaderPositionColor);
            deviceContext.PSSetShader(pixelShaderPositionColor);
            deviceContext.Draw((uint)signalVerticesBufferSize, 0);
        }

        // Cube
        if (drawCube)
        {
            deviceContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
            deviceContext.IASetInputLayout(inputLayoutPositionTexture);
            deviceContext.IASetVertexBuffer(0, cubeVertexBuffer, (uint)VertexPositionNormalTexture.SizeInBytes);
            deviceContext.IASetIndexBuffer(cubeIndexBuffer, Format.R16_UInt, 0);
            deviceContext.VSSetShader(vertexShaderPositionTexture);
            deviceContext.VSSetConstantBuffer(0, constantBuffer);
            deviceContext.PSSetShader(pixelShaderPositionTexture);
            deviceContext.PSSetShaderResource(0, cubeSrv);
            deviceContext.PSSetSampler(0, cubeSampler);
            deviceContext.DrawIndexed(36, 0, 0);
        }

        viewport.Present();
    }

    internal void OnUpdate()
    {
        if (deviceContext is null) return;

        if (drawGrid || drawLine)
        {
            var view = Matrix4x4.CreateLookAt(new Vector3(eyeX, eyeY, eyeZ), new Vector3(atX, atY, atZ), new Vector3(upX, upY, upZ));
            var aspect = (float)leftControl.ClientSize.Width / leftControl.ClientSize.Height;
            var projection = Matrix4x4.CreatePerspectiveFieldOfView((float)Math.PI / 4, aspect, 0.1f, 100);
            var vp = Matrix4x4.Multiply(view, projection);

            MappedSubresource mapped = deviceContext.Map(constantBuffer2, 0, MapMode.WriteDiscard);
            Unsafe.Copy(mapped.DataPointer.ToPointer(), ref vp);
            deviceContext.Unmap(constantBuffer2, 0);
        }

        if (drawCube)
        {
            var time = clock.ElapsedMilliseconds / 1000.0f;
            var world = Matrix4x4.CreateRotationX(time) * Matrix4x4.CreateRotationY(time * 2) * Matrix4x4.CreateRotationZ(time * .7f);
            var view = Matrix4x4.CreateLookAt(new Vector3(0, 0, 25f), Vector3.Zero, new Vector3(upX, upY, upZ));
            var aspect = (float)leftControl.ClientSize.Width / leftControl.ClientSize.Height;
            var proj = Matrix4x4.CreatePerspectiveFieldOfView((float)Math.PI / 4, aspect, 0.1f, 100);
            var wvp = Matrix4x4.Multiply(world, Matrix4x4.Multiply(view, proj));

            MappedSubresource mapped = deviceContext.Map(constantBuffer, 0, MapMode.WriteDiscard);
            Unsafe.Copy(mapped.DataPointer.ToPointer(), ref wvp);
            deviceContext.Unmap(constantBuffer, 0);
        }
    }

    #endregion

    #region Draw State

    public void SetDrawObject(string name)
    {
        drawGrid = drawLine = drawCube = drawText = false;

        switch (name)
        {
            case "drawGrid": drawGrid = true; break;
            case "drawLine": drawLine = true; break;
            case "drawCube": drawCube = true; break;
            case "drawText": drawText = true; break;
            case "drawAll": drawGrid = drawLine = drawCube = drawText = true; break;
        }
    }

    #endregion

    #region Helpers

    private static Span<byte> CompileBytecode(string shaderName, string entryPoint, string profile)
    {
        string shaderFile = Path.Combine(AppContext.BaseDirectory, "Assets", shaderName);
        Compiler.CompileFromFile(shaderFile, entryPoint, profile, out Blob blob, out _);
        return blob.AsBytes();
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        leftViewport?.Dispose();
        rightViewport?.Dispose();

        device.Dispose();
        deviceContext.Dispose();

        gridBuffer.Dispose();
        signalBuffer.Dispose();
        constantBuffer.Dispose();
        constantBuffer2.Dispose();
        vertexBuffer.Dispose();
        vertexBuffer2.Dispose();
        indexBuffer.Dispose();
        indexBuffer2.Dispose();

        pixelShaderPositionColor.Dispose();
        pixelShaderPositionTexture.Dispose();
        vertexShaderPositionColor.Dispose();
        vertexShaderPositionTexture.Dispose();

#if DEBUG
        debugInterface?.ReportLiveDeviceObjects(ReportLiveDeviceObjectFlags.Summary);
        debugInterface?.Dispose();
        MainWindow.InfoManager?.PrintMessages();
#endif
    }

    #endregion
}