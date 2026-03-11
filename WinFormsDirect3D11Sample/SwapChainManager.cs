using SharpGen.Runtime;
using Vortice.Direct2D1;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace WinFormsDirect3D11Sample
{
    /// <summary>
    /// Manages all swap-chain related resources for a single viewport/control.
    /// Single responsibility: swap chain, render targets, and depth stencil for one output window.
    /// </summary>
    public sealed class SwapChainManager : IDisposable
    {
        #region Properties

        public IDXGISwapChain1 SwapChain { get; }
        public ID3D11RenderTargetView RenderTargetView { get; }
        public ID3D11DepthStencilView DepthStencilView { get; }
        public ID2D1RenderTarget RenderTarget2D { get; }

        // Kept for Dispose — not exposed publicly
        private readonly ID3D11Texture2D backBufferTexture;
        private readonly ID3D11Texture2D depthStencilTexture;

        #endregion

        #region Constructor (private — use factory method)

        private SwapChainManager(
            IDXGISwapChain1 swapChain,
            ID3D11Texture2D backBufferTexture,
            ID3D11RenderTargetView renderTargetView,
            ID3D11Texture2D depthStencilTexture,
            ID3D11DepthStencilView depthStencilView,
            ID2D1RenderTarget renderTarget2D)
        {
            SwapChain = swapChain;
            this.backBufferTexture = backBufferTexture;
            RenderTargetView = renderTargetView;
            this.depthStencilTexture = depthStencilTexture;
            DepthStencilView = depthStencilView;
            RenderTarget2D = renderTarget2D;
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
            // --- SwapChain ---
            var swapChainDesc = new SwapChainDescription1
            {
                Width = (uint)control.ClientSize.Width,
                Height = (uint)control.ClientSize.Height,
                Format = Format.R8G8B8A8_UNorm,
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

            dxgiFactory.MakeWindowAssociation(control.Handle, WindowAssociationFlags.IgnoreAltEnter);

            // --- RenderTargetView ---
            var backBufferTexture = swapChain.GetBuffer<ID3D11Texture2D>(0);
            var renderTargetView = device.CreateRenderTargetView(backBufferTexture);

            // --- DepthStencil ---
            var depthStencilTexture = device.CreateTexture2D(
                Format.D32_Float,
                (uint)control.Width, (uint)control.Height,
                1, 1, null,
                BindFlags.DepthStencil);

            var depthStencilView = device.CreateDepthStencilView(
                depthStencilTexture!,
                new DepthStencilViewDescription(depthStencilTexture, DepthStencilViewDimension.Texture2D));

            // --- Direct2D RenderTarget (interop via DXGI surface) ---
            var renderTargetProperties = new RenderTargetProperties
            {
                Type = RenderTargetType.Default,
                DpiX = 96,
                DpiY = 96,
                PixelFormat = Vortice.DCommon.PixelFormat.Premultiplied
            };

            using var dxgiSurface = swapChain.GetBuffer<IDXGISurface>(0);
            var renderTarget2D = d2dFactory.CreateDxgiSurfaceRenderTarget(dxgiSurface, renderTargetProperties);

            return new SwapChainManager(
                swapChain,
                backBufferTexture,
                renderTargetView,
                depthStencilTexture,
                depthStencilView,
                renderTarget2D);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Presents the rendered frame. Throws if the device was removed.
        /// </summary>
        public void Present()
        {
            Result result = SwapChain.Present(1, PresentFlags.None);
            if (result.Failure && result.Code == Vortice.DXGI.ResultCode.DeviceRemoved.Code)
            {
                throw new InvalidOperationException("D3D device removed during Present.");
            }
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            RenderTarget2D.Dispose();
            DepthStencilView.Dispose();
            depthStencilTexture.Dispose();
            RenderTargetView.Dispose();
            backBufferTexture.Dispose();
            SwapChain.Dispose();
        }

        #endregion
    }
}
