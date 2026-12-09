using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Size = System.Drawing.Size;

namespace WinFormsDirect3D11Sample.Rendering;

internal sealed class TextOverlay : IDisposable
{
    private readonly IDWriteTextFormat format;

    public TextOverlay()
    {
        using var factory = DWrite.DWriteCreateFactory<IDWriteFactory>();
        format = factory.CreateTextFormat("Arial", 20.0f);
        try
        {
            format.TextAlignment = TextAlignment.Center;
            format.ParagraphAlignment = ParagraphAlignment.Center;
        }
        catch
        {
            format.Dispose();
            throw;
        }
    }

    public void Draw(ID2D1RenderTarget target, Size size, Color4 color)
    {
        using var brush = target.CreateSolidColorBrush(color);
        var height = size.Height / 5;
        var bounds = new Rect(0, height * 4, size.Width, height);

        target.BeginDraw();
        target.Clear(Colors.CornflowerBlue);
        target.DrawText("DirectWrite & Direct2D", format, bounds, brush);
        target.EndDraw().CheckError();
    }

    public void Dispose() => format.Dispose();
}
