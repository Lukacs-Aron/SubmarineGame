using Silk.NET.OpenGL;
using StbImageSharp;

namespace SubmarineGame
{
    internal class GlObject : IDisposable
    {
        private const int PositionComponents = 3;      // x, y, z
        private const int NormalComponents = 3;        // nx, ny, nz
        private const int ColorComponents = 4;         // r, g, b, a
        private const int TexCoordComponents = 2;      // u, v

        private const uint PositionLocation = 0;
        private const uint ColorLocation = 1;
        private const uint NormalLocation = 2;
        private const uint TexCoordLocation = 3;

        private const int CubeFaces = 6;
        private const int VerticesPerQuad = 4;
        private const int SkyboxVertexCount = CubeFaces * VerticesPerQuad;
        private const int AlphaChannelOffset = 3;

        private const float DefaultTerrainWaveFreq = 0.12f;
        private const float DefaultTerrainWaveAmp = 1.2f;
        private const float DefaultTerrainBaseY = -5.0f;
        private const float TerrainTexTileFactor = 4.0f;
        private const float SandColorR = 0.76f;
        private const float SandColorG = 0.70f;
        private const float SandColorB = 0.50f;
        private const float FullAlpha = 1.0f;

        private readonly uint vao;
        private readonly uint vertices;
        private readonly uint colors;
        private readonly uint indices;
        private readonly uint indexArrayLength;
        private readonly GL Gl;
        private bool disposedValue;

        public uint? Texture { get; }

        private GlObject(GL gl, uint vao, uint vertices, uint colors, uint? texture, uint indices, uint indexArrayLength)
        {
            Gl = gl;
            this.vao = vao;
            this.vertices = vertices;
            this.colors = colors;
            Texture = texture;
            this.indices = indices;
            this.indexArrayLength = indexArrayLength;
        }

        public static unsafe GlObject CreateSkyBox(GL gl, string textureName = "skybox.png")
        {
            float[] vertexArray = new float[]
            {
                // top face
                -0.5f,  0.5f,  0.5f,  0f, -1f,  0f,  1f/4f, 0f/3f,
                 0.5f,  0.5f,  0.5f,  0f, -1f,  0f,  2f/4f, 0f/3f,
                 0.5f,  0.5f, -0.5f,  0f, -1f,  0f,  2f/4f, 1f/3f,
                -0.5f,  0.5f, -0.5f,  0f, -1f,  0f,  1f/4f, 1f/3f,

                // front face
                -0.5f,  0.5f,  0.5f,  0f,  0f, -1f,  4f/4f, 1f/3f,
                -0.5f, -0.5f,  0.5f,  0f,  0f, -1f,  4f/4f, 2f/3f,
                 0.5f, -0.5f,  0.5f,  0f,  0f, -1f,  3f/4f, 2f/3f,
                 0.5f,  0.5f,  0.5f,  0f,  0f, -1f,  3f/4f, 1f/3f,

                // left face
                -0.5f,  0.5f,  0.5f,  1f,  0f,  0f,  0f/4f, 1f/3f,
                -0.5f,  0.5f, -0.5f,  1f,  0f,  0f,  1f/4f, 1f/3f,
                -0.5f, -0.5f, -0.5f,  1f,  0f,  0f,  1f/4f, 2f/3f,
                -0.5f, -0.5f,  0.5f,  1f,  0f,  0f,  0f/4f, 2f/3f,

                // bottom face
                -0.5f, -0.5f,  0.5f,  0f,  1f,  0f,  1f/4f, 3f/3f,
                 0.5f, -0.5f,  0.5f,  0f,  1f,  0f,  2f/4f, 3f/3f,
                 0.5f, -0.5f, -0.5f,  0f,  1f,  0f,  2f/4f, 2f/3f,
                -0.5f, -0.5f, -0.5f,  0f,  1f,  0f,  1f/4f, 2f/3f,

                // back face
                 0.5f,  0.5f, -0.5f,  0f,  0f,  1f,  2f/4f, 1f/3f,
                -0.5f,  0.5f, -0.5f,  0f,  0f,  1f,  1f/4f, 1f/3f,
                -0.5f, -0.5f, -0.5f,  0f,  0f,  1f,  1f/4f, 2f/3f,
                 0.5f, -0.5f, -0.5f,  0f,  0f,  1f,  2f/4f, 2f/3f,

                // right face
                 0.5f,  0.5f,  0.5f, -1f,  0f,  0f,  3f/4f, 1f/3f,
                 0.5f,  0.5f, -0.5f, -1f,  0f,  0f,  2f/4f, 1f/3f,
                 0.5f, -0.5f, -0.5f, -1f,  0f,  0f,  2f/4f, 2f/3f,
                 0.5f, -0.5f,  0.5f, -1f,  0f,  0f,  3f/4f, 2f/3f,
            };

            float[] colorArray = new float[SkyboxVertexCount * ColorComponents];
            for (int i = 0; i < SkyboxVertexCount; i++)
            {
                colorArray[i * ColorComponents + AlphaChannelOffset] = FullAlpha;
            }

            uint[] indexArray = new uint[]
            {
                0, 2, 1,    0, 3, 2,
                4, 6, 5,    4, 7, 6,
                8, 10, 9,   10, 8, 11,
                12, 13, 14, 12, 14, 15,
                17, 19, 16, 17, 18, 19,
                20, 21, 22, 20, 22, 23
            };

            ImageResult skyboxImage = ReadTextureImage(textureName);
            return CreateGlObjectFromDescriptions(gl, vertexArray, colorArray, indexArray, skyboxImage, TextureWrapMode.ClampToEdge);
        }

        public static GlObject CreateTerrain(GL gl, int size = 60, float tileScale = 2.0f, string? textureName = null)
        {
            List<float> vertices = new();
            List<float> colors = new();
            List<uint> indices = new();

            float half = size * tileScale / 2f;

            for (int z = 0; z <= size; z++)
            {
                for (int x = 0; x <= size; x++)
                {
                    float wx = x * tileScale - half;
                    float wz = z * tileScale - half;
                    float wy = (float)(Math.Sin(wx * DefaultTerrainWaveFreq) * Math.Cos(wz * DefaultTerrainWaveFreq) * DefaultTerrainWaveAmp) + DefaultTerrainBaseY;

                    vertices.Add(wx);
                    vertices.Add(wy);
                    vertices.Add(wz);

                    vertices.Add(0f);
                    vertices.Add(1f);
                    vertices.Add(0f);

                    if (textureName != null)
                    {
                        vertices.Add(x / TerrainTexTileFactor);
                        vertices.Add(z / TerrainTexTileFactor);
                    }

                    colors.AddRange(new[] { SandColorR, SandColorG, SandColorB, FullAlpha });
                }
            }

            int row = size + 1;
            for (int z = 0; z < size; z++)
            {
                for (int x = 0; x < size; x++)
                {
                    uint tl = (uint)(z * row + x);
                    uint tr = tl + 1;
                    uint bl = (uint)((z + 1) * row + x);
                    uint br = bl + 1;

                    indices.Add(tl); indices.Add(bl); indices.Add(tr);
                    indices.Add(tr); indices.Add(bl); indices.Add(br);
                }
            }

            ImageResult? tex = textureName != null ? ReadTextureImage(textureName) : null;
            return CreateGlObjectFromDescriptions(gl, vertices.ToArray(), colors.ToArray(), indices.ToArray(), tex);
        }

        public static ImageResult ReadTextureImage(string textureName)
        {
            string fullName = "SubmarineGame.Resources." + textureName;
            using Stream? stream = typeof(GlObject).Assembly.GetManifestResourceStream(fullName);
            if (stream == null)
                throw new FileNotFoundException($"Texture cannot be found: {fullName}");

            return ImageResult.FromStream(stream, StbImageSharp.ColorComponents.RedGreenBlueAlpha);
        }

        internal static unsafe GlObject CreateGlObjectFromDescriptions(
            GL gl,
            float[] vertexArray,
            float[] colorArray,
            uint[] indexArray,
            ImageResult? textureImage = null,
            TextureWrapMode wrapMode = TextureWrapMode.Repeat)
        {
            uint vao = gl.GenVertexArray();
            gl.BindVertexArray(vao);

            uint offsetPos = 0;
            uint offsetNormal = offsetPos + (PositionComponents * sizeof(float));
            uint offsetTexture = offsetNormal + (NormalComponents * sizeof(float));
            uint vertexSize = textureImage == null
                ? offsetTexture
                : offsetTexture + (TexCoordComponents * sizeof(float));

            uint vertices = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)vertexArray.AsSpan(), GLEnum.StaticDraw);
            gl.VertexAttribPointer(PositionLocation, PositionComponents, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            gl.EnableVertexAttribArray(PositionLocation);
            gl.VertexAttribPointer(NormalLocation, NormalComponents, VertexAttribPointerType.Float, true, vertexSize, (void*)offsetNormal);
            gl.EnableVertexAttribArray(NormalLocation);

            if (textureImage != null)
            {
                gl.VertexAttribPointer(TexCoordLocation, TexCoordComponents, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetTexture);
                gl.EnableVertexAttribArray(TexCoordLocation);
            }

            gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            uint colors = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)colorArray.AsSpan(), GLEnum.StaticDraw);
            gl.VertexAttribPointer(ColorLocation, ColorComponents, VertexAttribPointerType.Float, false, 0, null);
            gl.EnableVertexAttribArray(ColorLocation);
            gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            uint indices = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)indexArray.AsSpan(), GLEnum.StaticDraw);
            gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
            gl.BindVertexArray(0);

            uint? texture = null;
            if (textureImage != null)
            {
                texture = gl.GenTexture();
                gl.ActiveTexture(TextureUnit.Texture0);
                gl.BindTexture(TextureTarget.Texture2D, texture.Value);

                var textureBytes = (ReadOnlySpan<byte>)textureImage.Data.AsSpan();
                gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba,
                    (uint)textureImage.Width, (uint)textureImage.Height, 0,
                    PixelFormat.Rgba, PixelType.UnsignedByte, textureBytes);

                gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)wrapMode);
                gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)wrapMode);
                gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
                gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
                gl.BindTexture(TextureTarget.Texture2D, 0);
            }

            return new GlObject(gl, vao, vertices, colors, texture, indices, (uint)indexArray.Length);
        }

        internal unsafe void Draw()
        {
            Gl.BindVertexArray(vao);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.DrawElements(PrimitiveType.Triangles, indexArrayLength, DrawElementsType.UnsignedInt, null);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
            Gl.BindVertexArray(0);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                Gl.DeleteBuffer(vertices);
                Gl.DeleteBuffer(colors);
                Gl.DeleteBuffer(indices);
                if (Texture.HasValue)
                    Gl.DeleteTexture(Texture.Value);
                Gl.DeleteVertexArray(vao);
                disposedValue = true;
            }
        }

        ~GlObject() => Dispose(false);

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}