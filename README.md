# Direct3D11 examples written in C# using Vortice.Windows in a WinForms window

This example uses the Vortice.Direct3D11 (https://github.com/amerkoleci/Vortice.Windows) library to draw primitives in a WinForms window.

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
dotnet build WinFormsDirect3D11Sample.slnx
dotnet run --project WinFormsDirect3D11Sample/WinFormsDirect3D11Sample.csproj
```

In Visual Studio, open `WinFormsDirect3D11Sample.slnx` and select `WinFormsDirect3D11Sample` as the startup project.

- `Direct3D11Sample.Core` contains the renderer, demo scene, shaders, and textures.
- `WinFormsDirect3D11Sample` hosts the scene in two WinForms controls and connects each control to its DXGI swap chain.
