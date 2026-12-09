namespace WinFormsDirect3D11Sample.Interfaces
{
    /// <summary>
    /// Represents a Direct3D renderer that can be initialised and rendered.
    /// Consumers of this interface do not need to know about draw-state management.
    /// </summary>
    public interface IRenderer
    {
        /// <summary>
        /// Initialises the renderer against the given WinForms controls.
        /// Must be called after the controls have valid window handles.
        /// </summary>
        RendererInfo OnInit(Control left, Control right);
        void OnRender();
    }

    public sealed record RendererInfo(string AdapterName, string FeatureLevel, string Resolution);

    /// <summary>
    /// Represents an object whose active draw target can be changed by name.
    /// Consumers of this interface do not need to know about rendering internals.
    /// </summary>
    public interface IDrawTarget
    {
        IReadOnlyList<DrawCommand> Commands { get; }
        void SetDrawObject(string name);
    }

    public sealed record DrawCommand(string Name, string Label);
}
