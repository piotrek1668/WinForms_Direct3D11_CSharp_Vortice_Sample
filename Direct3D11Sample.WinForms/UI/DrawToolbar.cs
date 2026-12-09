namespace Direct3D11Sample.WinForms.UI;

/// <summary>
/// Builds and manages a row of draw-command buttons inside a parent control.
/// </summary>
public sealed class DrawToolbar
{
    private const int ButtonWidth = 200;
    private const int ButtonHeight = 30;
    private const int Offset = 5;
    private const int TopMargin = 10;

    private readonly Control parent;
    private readonly Action<string> onClick;
    private int nextX = 10;

    /// <summary>
    /// Creates a toolbar that adds buttons to <paramref name="parent"/>.
    /// </summary>
    /// <param name="parent">The WinForms container to add buttons to.</param>
    /// <param name="onClick">Callback invoked with the button's Name when clicked.</param>
    public DrawToolbar(Control parent, Action<string> onClick)
    {
        this.parent = parent;
        this.onClick = onClick;
    }

    /// <summary>
    /// Registers a new button. Automatically positions it to the right of the previous one.
    /// </summary>
    /// <param name="name">Button name — passed to the onClick callback and used by SceneState.</param>
    /// <param name="label">Display text shown on the button.</param>
    public Button Register(string name, string label)
    {
        var button = new Button
        {
            Name = name,
            Text = label,
            Size = new Size(ButtonWidth, ButtonHeight),
            Location = new Point(nextX, TopMargin)
        };

        button.Click += (_, _) => onClick(button.Name);

        parent.Controls.Add(button);

        nextX += ButtonWidth + Offset;

        return button;
    }

    /// <summary>
    /// Returns the Y coordinate immediately below the toolbar row.
    /// Use this to position the next control beneath the buttons.
    /// </summary>
    public int Bottom => TopMargin + ButtonHeight + Offset;
}
