using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Direct3D11;

namespace WinFormsDirect3D11Sample
{
    /// <summary>
    /// Encapsulates a matched vertex shader, pixel shader, and input layout
    /// compiled from a single HLSL file.
    /// Single responsibility: shader compilation and pipeline binding for one shader pair.
    /// </summary>
    public sealed class ShaderPipeline : IDisposable
    {
        #region Properties

        public ID3D11VertexShader VertexShader { get; }
        public ID3D11PixelShader PixelShader { get; }
        public ID3D11InputLayout InputLayout { get; }

        #endregion

        #region Constructor (private — use factory method)

        private ShaderPipeline(
            ID3D11VertexShader vertexShader,
            ID3D11PixelShader pixelShader,
            ID3D11InputLayout inputLayout)
        {
            VertexShader = vertexShader;
            PixelShader = pixelShader;
            InputLayout = inputLayout;
        }

        #endregion

        #region Factory

        /// <summary>
        /// Compiles VS and PS from <paramref name="hlslFile"/> and creates the matching input layout.
        /// Assumes entry points "VSMain" / "PSMain" and shader models "vs_4_0" / "ps_4_0".
        /// </summary>
        public static ShaderPipeline Create(
            ID3D11Device1 device,
            string hlslFile,
            InputElementDescription[] inputElements)
        {
            Span<byte> vsBytes = CompileBytecode(hlslFile, "VSMain", "vs_4_0");
            Span<byte> psBytes = CompileBytecode(hlslFile, "PSMain", "ps_4_0");

            var vertexShader = device.CreateVertexShader(vsBytes);
            var pixelShader = device.CreatePixelShader(psBytes);
            var inputLayout = device.CreateInputLayout(inputElements, vsBytes);

            return new ShaderPipeline(vertexShader, pixelShader, inputLayout);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Binds the vertex shader, pixel shader, and input layout to the pipeline.
        /// Call once before issuing draw calls for this shader pair.
        /// </summary>
        public void Bind(ID3D11DeviceContext1 context)
        {
            context.IASetInputLayout(InputLayout);
            context.VSSetShader(VertexShader);
            context.PSSetShader(PixelShader);
        }

        #endregion

        #region Helpers

        private static Span<byte> CompileBytecode(string shaderName, string entryPoint, string profile)
        {
            string shaderFile = Path.Combine(AppContext.BaseDirectory, "Assets", shaderName);
            Compiler.CompileFromFile(shaderFile, entryPoint, profile, out Blob blob, out _);
            return blob.AsBytes();
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            InputLayout.Dispose();
            PixelShader.Dispose();
            VertexShader.Dispose();
        }

        #endregion
    }
}
