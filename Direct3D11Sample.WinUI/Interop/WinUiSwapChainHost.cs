using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using Direct3D11Sample.Interfaces;
using Microsoft.UI.Xaml.Controls;
using Vortice.Direct3D11;
using Vortice.DXGI;
using WinRT;

namespace Direct3D11Sample.WinUI.Interop;

internal sealed class WinUiSwapChainHost(SwapChainPanel panel) : ISwapChainHost, IDisposable
{
    private IDXGISwapChain2? attachedSwapChain;

    private float ScaleX => panel.CompositionScaleX > 0 ? panel.CompositionScaleX : 1f;
    private float ScaleY => panel.CompositionScaleY > 0 ? panel.CompositionScaleY : 1f;

    public Size PixelSize => new(
        (int)Math.Ceiling(panel.ActualWidth * ScaleX),
        (int)Math.Ceiling(panel.ActualHeight * ScaleY));

    public IDXGISwapChain1 CreateSwapChain(IDXGIFactory2 factory, ID3D11Device1 device, Size pixelSize)
    {
        var description = new SwapChainDescription1
        {
            Width = (uint)pixelSize.Width,
            Height = (uint)pixelSize.Height,
            Format = Format.B8G8R8A8_UNorm,
            BufferCount = 2,
            BufferUsage = Usage.RenderTargetOutput,
            SampleDescription = SampleDescription.Default,
            Scaling = Scaling.Stretch,
            SwapEffect = SwapEffect.FlipSequential,
            AlphaMode = AlphaMode.Ignore
        };

        using var createdSwapChain = factory.CreateSwapChainForComposition(device, description, null);
        var swapChain = createdSwapChain.QueryInterface<IDXGISwapChain2>();
        try
        {
            ApplyCompositionScale(swapChain);
            SetSwapChain(swapChain.NativePointer);
            attachedSwapChain = swapChain;
            panel.CompositionScaleChanged += OnCompositionScaleChanged;
            return swapChain;
        }
        catch
        {
            try
            {
                Dispose();
            }
            finally
            {
                swapChain.Dispose();
            }

            throw;
        }
    }

    public void Dispose()
    {
        if (attachedSwapChain is null)
        {
            return;
        }

        panel.CompositionScaleChanged -= OnCompositionScaleChanged;
        attachedSwapChain = null;
        SetSwapChain(0);
    }

    private void OnCompositionScaleChanged(SwapChainPanel sender, object args)
    {
        if (attachedSwapChain is { } swapChain)
        {
            ApplyCompositionScale(swapChain);
        }
    }

    private void ApplyCompositionScale(IDXGISwapChain2 swapChain)
    {
        // The back buffer uses pixels. The panel places it in XAML layout units.
        var transform = Matrix3x2.CreateScale(1f / ScaleX, 1f / ScaleY);
        swapChain.MatrixTransform = transform;
    }

    private void SetSwapChain(nint swapChain)
        => Marshal.ThrowExceptionForHR(panel.As<ISwapChainPanelNative>().SetSwapChain(swapChain));

    // ABI from microsoft.ui.xaml.media.dxinterop.h.
    [ComImport, Guid("63aad0b8-7c24-40ff-85a8-640d944cc325")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISwapChainPanelNative
    {
        [PreserveSig]
        int SetSwapChain(nint swapChain);
    }
}
