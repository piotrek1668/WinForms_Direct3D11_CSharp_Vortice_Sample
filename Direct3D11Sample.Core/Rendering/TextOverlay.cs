using Direct3D11Sample.Interfaces;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace Direct3D11Sample.Rendering;

internal sealed class TextOverlay : ISceneLayer
{
    internal static SceneLayer Standalone { get; } = new(
        [], _ => new TextOverlay("Direct2D + DirectWrite", "A Direct2D panel with text drawn into the back buffer.", true), DrawOrder: 1);

    internal static SceneLayer Combined { get; } = new(
        [], _ => new TextOverlay("Composing a frame", "Vertex colors   /   Texture sampling   /   DirectWrite overlay", false), DrawOrder: 1);

    private readonly IDWriteTextFormat headingFormat;
    private readonly IDWriteTextFormat captionFormat;
    private readonly string heading;
    private readonly string caption;
    private readonly bool standalone;

    private TextOverlay(string heading, string caption, bool standalone)
    {
        this.heading = heading;
        this.caption = caption;
        this.standalone = standalone;

        using var factory = DWrite.DWriteCreateFactory<IDWriteFactory>();
        headingFormat = CreateFormat(factory, 24f);
        try
        {
            captionFormat = CreateFormat(factory, 16f);
        }
        catch
        {
            headingFormat.Dispose();
            throw;
        }
    }

    private static IDWriteTextFormat CreateFormat(IDWriteFactory factory, float size)
    {
        var format = factory.CreateTextFormat("Segoe UI", size);
        try
        {
            format.TextAlignment = TextAlignment.Center;
            format.ParagraphAlignment = ParagraphAlignment.Center;
            return format;
        }
        catch
        {
            format.Dispose();
            throw;
        }
    }

    public void Draw(in SceneFrame frame, ISceneVisibility visibility)
    {
        // Submit Direct3D work before Direct2D draws to the same surface.
        frame.Context.UnsetRenderTargets();
        frame.Context.Flush();

        var target = frame.Target;
        using var panel = target.CreateSolidColorBrush(new Color4(0.06f, 0.10f, 0.18f, 1f));
        using var text = target.CreateSolidColorBrush(Colors.White);

        var width = frame.Size.Width;
        var height = frame.Size.Height;
        var band = Math.Min(56f, height * 0.2f);

        target.BeginDraw();
        if (standalone)
        {
            target.Clear(new Color4(0.13f, 0.19f, 0.29f, 1f));
            var top = height / 2f - band;
            var inset = width * 0.08f;
            target.FillRectangle(Rect.FromLTRB(inset, top, width - inset, top + 2f * band), panel);
            target.DrawText(heading, headingFormat, Rect.FromLTRB(inset, top, width - inset, top + band), text);
            target.DrawText(caption, captionFormat, Rect.FromLTRB(inset, top + band, width - inset, top + 2f * band), text);
        }
        else
        {
            target.FillRectangle(Rect.FromLTRB(0, 0, width, band), panel);
            target.FillRectangle(Rect.FromLTRB(0, height - band, width, height), panel);
            target.DrawText(heading, headingFormat, Rect.FromLTRB(0, 0, width, band), text);
            target.DrawText(caption, captionFormat, Rect.FromLTRB(0, height - band, width, height), text);
        }

        target.EndDraw().CheckError();
    }

    public void Dispose()
    {
        captionFormat.Dispose();
        headingFormat.Dispose();
    }
}
