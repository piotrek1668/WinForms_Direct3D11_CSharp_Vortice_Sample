namespace WinFormsDirect3D11Sample
{
    /// <summary>
    /// Defines which scene elements are currently active for rendering.
    /// Combinable via bitwise OR.
    /// </summary>
    [Flags]
    public enum DrawFlags
    {
        None = 0,
        Grid = 1 << 0,
        Line = 1 << 1,
        Cube = 1 << 2,
        Text = 1 << 3,
        All = Grid | Line | Cube | Text
    }

    /// <summary>
    /// Holds and manages the current draw state of the scene.
    /// Single responsibility: which objects are visible, and how to change that.
    /// </summary>
    public sealed class SceneState
    {
        #region Properties

        public DrawFlags ActiveFlags { get; private set; } = DrawFlags.None;

        public bool DrawGrid => ActiveFlags.HasFlag(DrawFlags.Grid);
        public bool DrawLine => ActiveFlags.HasFlag(DrawFlags.Line);
        public bool DrawCube => ActiveFlags.HasFlag(DrawFlags.Cube);
        public bool DrawText => ActiveFlags.HasFlag(DrawFlags.Text);

        #endregion

        #region Methods

        /// <summary>
        /// Sets the active draw flags by button name.
        /// Replaces the former magic-string switch in Direct3D11.SetDrawObject().
        /// </summary>
        /// <exception cref="ArgumentException">Thrown for unknown button names.</exception>
        public void SetFromButtonName(string name)
        {
            ActiveFlags = name switch
            {
                "drawGrid" => DrawFlags.Grid,
                "drawLine" => DrawFlags.Line,
                "drawCube" => DrawFlags.Cube,
                "drawText" => DrawFlags.Text,
                "drawAll" => DrawFlags.All,
                _ => throw new ArgumentException($"Unknown draw target: '{name}'", nameof(name))
            };
        }

        /// <summary>
        /// Directly sets the active flags — useful for testing or programmatic control.
        /// </summary>
        public void Set(DrawFlags flags) => ActiveFlags = flags;

        /// <summary>
        /// Enables additional flags without clearing existing ones.
        /// </summary>
        public void Enable(DrawFlags flags) => ActiveFlags |= flags;

        /// <summary>
        /// Disables specific flags without affecting others.
        /// </summary>
        public void Disable(DrawFlags flags) => ActiveFlags &= ~flags;

        #endregion
    }
}
