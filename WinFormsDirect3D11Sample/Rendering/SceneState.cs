using WinFormsDirect3D11Sample.Interfaces;

namespace WinFormsDirect3D11Sample.Rendering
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
    ///
    /// OCP: Adding a new DrawFlags value (e.g. DrawFlags.Particles) automatically
    /// makes "drawParticles" a valid button name — no code changes required here.
    /// </summary>
    public sealed class SceneState : IDrawTarget
    {
        #region Fields

        // Built once at startup: maps "drawgrid" → DrawFlags.Grid, etc.
        // "drawAll" is handled separately as a special case.
        private static readonly IReadOnlyDictionary<string, DrawFlags> ButtonNameMap = BuildButtonNameMap();

        #endregion

        #region Properties

        public DrawFlags ActiveFlags { get; private set; } = DrawFlags.None;

        public bool DrawGrid => ActiveFlags.HasFlag(DrawFlags.Grid);
        public bool DrawLine => ActiveFlags.HasFlag(DrawFlags.Line);
        public bool DrawCube => ActiveFlags.HasFlag(DrawFlags.Cube);
        public bool DrawText => ActiveFlags.HasFlag(DrawFlags.Text);

        #endregion

        #region Methods

        /// <summary>
        /// Sets the active draw flags from a button name using the convention "draw{FlagName}".
        /// "drawAll" activates all flags. Unknown names throw <see cref="ArgumentException"/>.
        /// Adding a new <see cref="DrawFlags"/> value makes its button name valid automatically.
        /// </summary>
        /// <exception cref="ArgumentException">Thrown for unknown button names.</exception>
        public void SetDrawObject(string name)
        {
            if (name.Equals("drawAll", StringComparison.OrdinalIgnoreCase))
            {
                ActiveFlags = DrawFlags.All;
                return;
            }

            if (!ButtonNameMap.TryGetValue(name.ToLowerInvariant(), out var flag))
            {
                throw new ArgumentException(
                    $"Unknown draw target: '{name}'. Expected 'draw{{FlagName}}' or 'drawAll'.",
                    nameof(name));
            }

            ActiveFlags = flag;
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

        #region Helpers

        /// <summary>
        /// Builds the button-name → flag map from the enum definition via reflection.
        /// Skips composite values (None, All) whose numeric value is not a power of two.
        /// Convention: "draw" + flag name in lowercase → e.g. "drawgrid" → DrawFlags.Grid
        /// </summary>
        private static IReadOnlyDictionary<string, DrawFlags> BuildButtonNameMap()
        {
            var map = new Dictionary<string, DrawFlags>(StringComparer.OrdinalIgnoreCase);

            foreach (DrawFlags flag in Enum.GetValues<DrawFlags>())
            {
                // Skip None (0) and composite values like All
                var value = (int)flag;
                if (value == 0 || (value & (value - 1)) != 0)
                    continue;

                // Convention: "draw" + flag name → "drawGrid" → key "drawgrid"
                var key = $"draw{flag}".ToLowerInvariant();
                map[key] = flag;
            }

            return map;
        }

        #endregion
    }
}
