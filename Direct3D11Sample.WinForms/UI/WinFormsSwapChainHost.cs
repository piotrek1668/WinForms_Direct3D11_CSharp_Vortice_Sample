using Direct3D11Sample.Interfaces;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace Direct3D11Sample.WinForms.UI;

internal sealed class WinFormsSwapChainHost(Control control, bool stretch) : ISwapChainHost
{
    public Size PixelSize => control.ClientSize;

    public IDXGISwapChain1 CreateSwapChain(IDXGIFactory2 factory, ID3D11Device1 device, Size pixelSize)
    {
        var handle = control.Handle;
        var description = new SwapChainDescription1
        {
            Width = (uint)pixelSize.Width,
            Height = (uint)pixelSize.Height,
            Format = Format.B8G8R8A8_UNorm,
            BufferCount = 2,
            BufferUsage = Usage.RenderTargetOutput,
            SampleDescription = SampleDescription.Default,
            Scaling = stretch ? Scaling.Stretch : Scaling.None,
            SwapEffect = SwapEffect.FlipDiscard,
            AlphaMode = AlphaMode.Ignore
        };
        var fullscreen = new SwapChainFullscreenDescription { Windowed = true };
        var swapChain = factory.CreateSwapChainForHwnd(device, handle, description, fullscreen);
        try
        {
            factory.MakeWindowAssociation(handle, WindowAssociationFlags.IgnoreAltEnter);
            return swapChain;
        }
        catch
        {
            swapChain.Dispose();
            throw;
        }
    }
}
