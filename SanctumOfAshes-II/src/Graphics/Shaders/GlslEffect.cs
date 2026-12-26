using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshesII.Graphics.Shaders;

/// <summary>Shape of a shader uniform as laid out in vec4 registers.</summary>
public enum UniformKind
{
    Float,
    Vector2,
    Vector3,
    Vector4,
    Matrix
}

/// <summary>A uniform declared by one shader stage; <paramref name="Count"/> above zero declares an array.</summary>
public readonly record struct Uniform(string Name, UniformKind Kind, int Count = 0);

/// <summary>
/// Builds a MonoGame <see cref="Effect"/> directly from GLSL source by emitting the MGFX (version 11)
/// container at runtime. This avoids the MGCB/mgfxc toolchain, which needs Wine to compile HLSL on macOS.
/// DesktopGL only.
/// </summary>
public static class GlslEffect
{
    private const int MgfxVersion = 11;
    private static int _nextKey = 0x53414F32;

    public static Effect Create(
        GraphicsDevice device,
        string name,
        string vertexBody,
        Uniform[] vertexUniforms,
        (string Name, VertexElementUsage Usage, int Index)[] attributes,
        string pixelBody,
        Uniform[] pixelUniforms,
        string[] samplers)
    {
        var parameters = new List<Uniform>();
        foreach (var u in vertexUniforms.Concat(pixelUniforms))
        {
            if (!parameters.Any(p => p.Name == u.Name)) parameters.Add(u);
        }

        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write("MGFX"u8);
        w.Write((byte)MgfxVersion);
        w.Write((byte)0); // OpenGL profile
        w.Write(_nextKey++);

        // Constant buffers: one vec4 array per stage.
        w.Write(2);
        string vsSource = WriteConstantBuffer(w, "vs_uniforms_vec4", vertexUniforms, parameters) + vertexBody;
        string psSource = WriteConstantBuffer(w, "ps_uniforms_vec4", pixelUniforms, parameters) + pixelBody;

        w.Write(2);
        WriteShader(w, true, name, vsSource, [], 0, attributes, parameters.Count);
        WriteShader(w, false, name, psSource, samplers, 1, [], parameters.Count);

        // Parameter table: uniforms first, then one texture per sampler.
        w.Write(parameters.Count + samplers.Length);
        foreach (var u in parameters) WriteUniformParameter(w, u);
        foreach (var s in samplers) WriteParameterHeader(w, 3, 7, s, 0, 0, elements: 0, members: true);

        w.Write(1);
        w.Write(name);
        w.Write(0); // annotations
        w.Write(1);
        w.Write("P0");
        w.Write(0);
        w.Write(0);
        w.Write(1);
        w.Write(false);
        w.Write(false);
        w.Write(false);
        w.Write("MGFX"u8);
        w.Flush();

        return new Effect(device, stream.ToArray());
    }

    private static int Registers(Uniform u) => (u.Kind == UniformKind.Matrix ? 4 : 1) * Math.Max(1, u.Count);

    private static string WriteConstantBuffer(BinaryWriter w, string bufferName, Uniform[] uniforms, List<Uniform> parameters)
    {
        int registers = Math.Max(1, uniforms.Sum(Registers));
        w.Write(bufferName);
        w.Write((short)(registers * 16));
        w.Write(uniforms.Length);

        var defines = new System.Text.StringBuilder();
        defines.Append($"uniform vec4 {bufferName}[{registers}];\n");
        int offset = 0;
        foreach (var u in uniforms)
        {
            w.Write(parameters.FindIndex(p => p.Name == u.Name));
            w.Write((ushort)(offset * 16));
            string at = $"{bufferName}[{offset}]";
            if (u.Kind == UniformKind.Matrix)
            {
                defines.Append($"#define {u.Name}(v) vec4(dot(v, {bufferName}[{offset}]), dot(v, {bufferName}[{offset + 1}]), dot(v, {bufferName}[{offset + 2}]), dot(v, {bufferName}[{offset + 3}]))\n");
            }
            else if (u.Count > 0)
            {
                defines.Append($"#define {u.Name}(i) {bufferName}[{offset} + (i)]\n");
            }
            else
            {
                string swizzle = u.Kind switch
                {
                    UniformKind.Float => ".x",
                    UniformKind.Vector2 => ".xy",
                    UniformKind.Vector3 => ".xyz",
                    _ => ""
                };
                defines.Append($"#define {u.Name} {at}{swizzle}\n");
            }
            offset += Registers(u);
        }
        return defines.ToString();
    }

    private static void WriteShader(
        BinaryWriter w,
        bool isVertex,
        string name,
        string source,
        string[] samplers,
        int constantBuffer,
        (string Name, VertexElementUsage Usage, int Index)[] attributes,
        int firstSamplerParameter)
    {
        w.Write(isVertex);
        w.Write(name);
        w.Write(isVertex ? "vs" : "ps");
        byte[] code = System.Text.Encoding.ASCII.GetBytes(source);
        w.Write(code.Length);
        w.Write(code);

        w.Write((byte)samplers.Length);
        for (int i = 0; i < samplers.Length; i++)
        {
            w.Write((byte)0); // sampler2D
            w.Write((byte)i);
            w.Write((byte)i);
            w.Write(false); // use device sampler state
            w.Write(samplers[i]);
            w.Write((byte)(firstSamplerParameter + i));
        }

        w.Write((byte)1);
        w.Write((byte)constantBuffer);

        w.Write((byte)attributes.Length);
        foreach (var (attribute, usage, index) in attributes)
        {
            w.Write(attribute);
            w.Write((byte)usage);
            w.Write((byte)index);
            w.Write((short)0);
        }
    }

    private static void WriteUniformParameter(BinaryWriter w, Uniform u)
    {
        (byte cls, int rows, int cols) = u.Kind switch
        {
            UniformKind.Float => ((byte)0, 1, 1),
            UniformKind.Vector2 => ((byte)1, 1, 2),
            UniformKind.Vector3 => ((byte)1, 1, 3),
            UniformKind.Vector4 => ((byte)1, 1, 4),
            _ => ((byte)2, 4, 4)
        };

        WriteParameterHeader(w, cls, 3, u.Name, rows, cols, u.Count, members: false);
        if (u.Count > 0)
        {
            w.Write(0); // struct members
            return;
        }
        w.Write(0); // struct members
        for (int i = 0; i < rows * cols; i++) w.Write(0f);
    }

    private static void WriteParameterHeader(BinaryWriter w, byte cls, byte type, string name, int rows, int cols, int elements, bool members)
    {
        w.Write(cls);
        w.Write(type);
        w.Write(name);
        w.Write(string.Empty); // semantic
        w.Write(0); // annotations
        w.Write((byte)rows);
        w.Write((byte)cols);
        w.Write(elements);
        for (int i = 0; i < elements; i++)
        {
            WriteParameterHeader(w, cls, type, string.Empty, rows, cols, 0, members: false);
            w.Write(0);
            for (int f = 0; f < rows * cols; f++) w.Write(0f);
        }
        if (members) w.Write(0); // texture parameters carry no data
    }
}
