using Direct3D11Sample.Interfaces;
using Direct3D11Sample.Rendering;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace Direct3D11Sample.WinForms.UI;

internal sealed class WinFormsSwapChainHost(Control control, bool stretch) : ISwapChainHost
{
    public Size PixelSize => control.ClientSize;

    public IDXGISwapChain1 CreateSwapChain(IDXGIFactory2 factory, ID3D11Device1 device, Size pixelSize)
        => HwndSwapChain.Create(factory, device, control.Handle, pixelSize, stretch);
}
