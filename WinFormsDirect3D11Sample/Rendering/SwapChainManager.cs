using Vortice.Direct2D1;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace WinFormsDirect3D11Sample.Rendering
{
    /// <summary>
    /// Manages all swap-chain related resources for a single viewport/control.
    /// Single responsibility: swap chain, render targets, and depth stencil for one output window.
    /// </summary>
    public sealed class SwapChainManager : IDisposable
    {
        #region Properties

        private readonly IDXGISwapChain1 swapChain;
        private Size bufferSize;

        public ID3D11RenderTargetView RenderTargetView { get; private set; } = null!;
        public ID3D11DepthStencilView DepthStencilView { get; private set; } = null!;
        public ID2D1RenderTarget RenderTarget2D { get; private set; } = null!;

        #endregion

        #region Constructor (private — use factory method)

        private SwapChainManager(IDXGISwapChain1 swapChain)
        {
            this.swapChain = swapChain;
        }

        #endregion

        #region Factory

        /// <summary>
        /// Creates a fully initialised <see cref="SwapChainManager"/> for the given control/window.
        /// </summary>
        public static SwapChainManager Create(
            ID3D11Device1 device,
            IDXGIFactory2 dxgiFactory,
            ID2D1Factory d2dFactory,
            Control control,
            bool stretch = true)
        {
            var size = new Size(Math.Max(1, control.ClientSize.Width), Math.Max(1, control.ClientSize.Height));
            // --- SwapChain ---
            var swapChainDesc = new SwapChainDescription1
            {
                Width = (uint)size.Width,
                Height = (uint)size.Height,
                Format = Format.B8G8R8A8_UNorm,
                BufferCount = 2,
                BufferUsage = Usage.RenderTargetOutput,
                SampleDescription = SampleDescription.Default,
                Scaling = stretch ? Scaling.Stretch : Scaling.None,
                SwapEffect = SwapEffect.FlipDiscard,
                AlphaMode = AlphaMode.Ignore
            };

            var fullscreenDesc = new SwapChainFullscreenDescription { Windowed = true };

            var swapChain = dxgiFactory.CreateSwapChainForHwnd(
                device, control.Handle, swapChainDesc, fullscreenDesc);

            var viewport = new SwapChainManager(swapChain);
            try
            {
                dxgiFactory.MakeWindowAssociation(control.Handle, WindowAssociationFlags.IgnoreAltEnter);
                viewport.CreateTargets(device, d2dFactory, size);
                return viewport;
            }
            catch
            {
                viewport.Dispose();
                throw;
            }
        }

        public void Resize(ID3D11Device1 device, ID3D11DeviceContext1 context, ID2D1Factory d2dFactory, Size size)
        {
            if (size == bufferSize)
                return;

            context.ClearState();
            ReleaseTargets();
            swapChain.ResizeBuffers(0, (uint)size.Width, (uint)size.Height, Format.Unknown, SwapChainFlags.None).CheckError();
            CreateTargets(device, d2dFactory, size);
        }

        private void CreateTargets(ID3D11Device1 device, ID2D1Factory d2dFactory, Size size)
        {
            using var backBuffer = swapChain.GetBuffer<ID3D11Texture2D>(0);
            RenderTargetView = device.CreateRenderTargetView(backBuffer);

            using var depthTexture = device.CreateTexture2D(
                Format.D32_Float, (uint)size.Width, (uint)size.Height, 1, 1, null, BindFlags.DepthStencil);
            DepthStencilView = device.CreateDepthStencilView(
                depthTexture, new DepthStencilViewDescription(depthTexture, DepthStencilViewDimension.Texture2D));

            var properties = new RenderTargetProperties
            {
                Type = RenderTargetType.Default,
                DpiX = 96,
                DpiY = 96,
                PixelFormat = Vortice.DCommon.PixelFormat.Premultiplied
            };
            using var surface = swapChain.GetBuffer<IDXGISurface>(0);
            RenderTarget2D = d2dFactory.CreateDxgiSurfaceRenderTarget(surface, properties);
            bufferSize = size;
        }

        #endregion

        #region Methods

        public void Present() => swapChain.Present(1, PresentFlags.None).CheckError();

        #endregion

        #region IDisposable

        public void Dispose()
        {
            ReleaseTargets();
            swapChain.Dispose();
        }

        private void ReleaseTargets()
        {
            RenderTarget2D?.Dispose();
            DepthStencilView?.Dispose();
            RenderTargetView?.Dispose();
            RenderTarget2D = null!;
            DepthStencilView = null!;
            RenderTargetView = null!;
            bufferSize = Size.Empty;
        }

        #endregion
    }
}
