# Direct3D 11 examples for WinForms, WPF, and WinUI 3

All three starters use [Vortice.Direct3D11](https://github.com/amerkoleci/Vortice.Windows) to draw the same sample scene.

Some code parts are taken from: https://github.com/amerkoleci/Vortice.Windows.Samples. Thank you.

---

Examples shown in tool:
- Grid of lines
- Text (DirectWrite, Direct2D)
- Cube (Textured)
- Line (Multicolor)

---

![image](https://user-images.githubusercontent.com/4056411/226169421-81fdd65d-ae5e-401c-aff6-8972241a5058.png)

---

## Build and run

On Windows, install the .NET 10 SDK and run:

```powershell
dotnet build Direct3D11Sample.slnx
dotnet run --project Direct3D11Sample.WinForms/Direct3D11Sample.WinForms.csproj
dotnet run --project Direct3D11Sample.Wpf/Direct3D11Sample.Wpf.csproj
dotnet run --project Direct3D11Sample.WinUI/Direct3D11Sample.WinUI.csproj
```

In Visual Studio, open `Direct3D11Sample.slnx` and choose a starter as the startup project. Select a draw command to display a sample, or choose **Draw all**.

- `Direct3D11Sample.Core` contains the renderer, demo scene, shaders, and textures.
- `Direct3D11Sample.WinForms` hosts the scene in two WinForms controls and connects each control to its DXGI swap chain.
- `Direct3D11Sample.Wpf` hosts the same scene in two native child windows using WPF's `HwndHost`. Keep WPF controls outside the viewport area, since WPF cannot draw over the hosted child windows.
- `Direct3D11Sample.WinUI` uses two `SwapChainPanel` controls. It runs unpackaged on x64 and carries the Windows App SDK runtime in its build output.
