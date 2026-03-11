namespace WinFormsDirect3D11Sample;

/// <summary>
/// Composition root — the only place in the application that knows about
/// concrete types. All other classes depend on interfaces only.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // MainWindow creates its own render controls in InitializeAdditionalControls().
        // Direct3D11 receives them after the window is constructed but before it is shown.
        // This keeps the composition root simple while respecting DIP everywhere else.
        using var window = new MainWindow(
            rendererFactory: (left, right, labelCallback) =>
            {
                var direct3D = new Direct3D11(labelCallback, left, right);

                try
                {
                    direct3D.OnInit();

#if DEBUG
                    MainWindow.InfoManager?.PrintMessages();
                    MainWindow.InfoManager?.Set();
#endif
                }
                catch
                {
                    direct3D.Dispose();
                    throw;
                }

                return direct3D;
            });

        Application.Run(window);
    }
}