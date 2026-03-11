namespace WinFormsDirect3D11Sample.Interfaces
{
    /// <summary>
    /// Represents a Direct3D renderer that can be initialised, updated, and rendered.
    /// Consumers of this interface do not need to know about draw-state management.
    /// </summary>
    public interface IRenderer : IDisposable
    {
        void OnInit();
        void OnUpdate();
        void OnRender();
    }

    /// <summary>
    /// Represents an object whose active draw target can be changed by name.
    /// Consumers of this interface do not need to know about rendering internals.
    /// </summary>
    public interface IDrawTarget
    {
        void SetDrawObject(string name);
    }
}
