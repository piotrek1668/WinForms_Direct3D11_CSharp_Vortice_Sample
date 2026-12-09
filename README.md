# Direct3D 11 desktop samples in C#

See how to embed a Direct3D 11 renderer in **WinForms, WPF, or WinUI 3**. All three starters use the same [Vortice.Windows](https://github.com/amerkoleci/Vortice.Windows) renderer and show a line grid, a multicolor line, a rotating textured cube, and Direct2D/DirectWrite text.

![WinForms demo with two Direct3D 11 viewports](https://user-images.githubusercontent.com/4056411/226169421-81fdd65d-ae5e-401c-aff6-8972241a5058.png)

## Quick start

Use Windows x64 and the .NET 10 SDK:

```powershell
dotnet build Direct3D11Sample.slnx
dotnet run --project Direct3D11Sample.WinForms
```

To try WPF or WinUI, substitute `Direct3D11Sample.Wpf` or `Direct3D11Sample.WinUI` in the run command. In Visual Studio, open [Direct3D11Sample.slnx](Direct3D11Sample.slnx) and choose a starter as the startup project. Click **Draw all** to see the full scene.

## Where to start

- [Core](Direct3D11Sample.Core/) — shared renderer, scene, shaders, and textures. Start in [DemoScene.cs](Direct3D11Sample.Core/Rendering/DemoScene.cs) to add a draw command.
- [WinForms](Direct3D11Sample.WinForms/) — renders into standard WinForms controls.
- [WPF](Direct3D11Sample.Wpf/) — hosts native render surfaces with `HwndHost`.
- [WinUI 3](Direct3D11Sample.WinUI/) — renders into `SwapChainPanel` controls. The unpackaged x64 build includes the Windows App SDK runtime.

For D3D11 resource diagnostics, set `D3D11_REPORT_LIVE_OBJECTS=1` before launching a Debug build with the debug layer available.

Parts of the renderer are based on [Vortice.Windows.Samples](https://github.com/amerkoleci/Vortice.Windows.Samples). See the [MIT license](LICENSE.txt).
