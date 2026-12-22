using ImGuiNET;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Windowing;
using System.Numerics;
using System.Reflection;

namespace SubmarineGame
{
    internal static class Program
    {
        private const int DefaultWindowWidth = 1024;
        private const int DefaultWindowHeight = 768;
        private const float FieldOfViewRad = MathF.PI / 3f;
        private const float NearPlane = 0.1f;
        private const float FarPlane = 200.0f;

        private const string ModelMatrixUniform = "uModel";
        private const string NormalMatrixUniform = "uNormal";
        private const string ViewMatrixUniform = "uView";
        private const string ProjectionMatrixUniform = "uProjection";
        private const string LightColorUniform = "uLightColor";
        private const string LightPositionUniform = "uLightPosition";
        private const string ViewPosUniform = "uViewPos";
        private const string ShininessUniform = "uShininess";
        private const string TextureUniform = "uTexture";
        private const string IsSkyboxUniform = "isSkybox";
        private const string HasTextureUniform = "hasTexture";
        private const string FogColorUniform = "uFogColor";
        private const string FogDensityUniform = "uFogDensity";

        private static readonly Vector3 LightColor = new(0.8f, 0.9f, 1.0f);
        private static readonly Vector3 LightPosition = new(0.0f, 30.0f, 10.0f);
        private static readonly Vector3 FogColor = new(0.02f, 0.12f, 0.25f);
        private const float FogDensity = 0.022f;
        private const float DefaultShininess = 32.0f;

        private static IWindow window = null!;
        private static GL Gl = null!;
        private static IInputContext inputContext = null!;
        private static IKeyboard? primaryKeyboard;
        private static ImGuiController controller = null!;
        private static uint program;

        private static Submarine submarine = new();
        private static CameraDescriptor cameraDescriptor = new();

        private static GlObject terrain = null!;
        private static GlObject submarineMesh = null!;
        private static GlObject? skybox;

        static void Main(string[] args)
        {
            WindowOptions options = WindowOptions.Default;
            options.Title = "Submarine Game - Teszt";
            options.Size = new Vector2D<int>(DefaultWindowWidth, DefaultWindowHeight);
            options.PreferredDepthBufferBits = 24;

            window = Window.Create(options);
            window.Load += Window_Load;
            window.Update += Window_Update;
            window.Render += Window_Render;
            window.Closing += Window_Closing;
            window.Run();
        }

        private static void Window_Load()
        {
            Gl = window.CreateOpenGL();
            inputContext = window.CreateInput();

            if (inputContext.Keyboards.Count > 0)
            {
                primaryKeyboard = inputContext.Keyboards[0];
                primaryKeyboard.KeyDown += Keyboard_KeyDown;
            }

            controller = new ImGuiController(Gl, window, inputContext);

            window.FramebufferResize += s => Gl.Viewport(s);

            Gl.ClearColor(FogColor.X, FogColor.Y, FogColor.Z, 1.0f);
            Gl.Enable(EnableCap.DepthTest);
            Gl.DepthFunc(DepthFunction.Lequal);

            program = CreateShaderProgram("Shaders.VertexShader.vert", "Shaders.FragmentShader.frag");
            Gl.UseProgram(program);

            terrain = GlObject.CreateTerrain(Gl);

            try
            {
                submarineMesh = ObjResourceReader.CreateObjectFromResource(
                    Gl, "submarine.obj", new[] { 0.9f, 0.7f, 0.1f, 1.0f }, null, 3.0f);
            }
            catch
            {
                submarineMesh = CreatePlaceholderSubmarine(Gl);
            }

            try
            {
                skybox = GlObject.CreateSkyBox(Gl, "skybox.png");
            }
            catch
            {
                skybox = null;
            }
        }

        private static void Keyboard_KeyDown(IKeyboard keyboard, Key key, int arg3)
        {
            if (key == Key.C)
            {
                cameraDescriptor.ToggleMode();
            }
            else if (key == Key.Escape)
            {
                window.Close();
            }
        }

        private static void Window_Update(double deltaTime)
        {
            float dt = (float)deltaTime;
            submarine.Update(dt, primaryKeyboard);
            cameraDescriptor.Update(submarine);
            controller.Update(dt);
        }

        private static unsafe void Window_Render(double deltaTime)
        {
            Gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
            Gl.UseProgram(program);

            Matrix4X4<float> viewMatrix = Matrix4X4.CreateLookAt(cameraDescriptor.Position, cameraDescriptor.Target, cameraDescriptor.UpVector);
            float aspectRatio = (float)window.Size.X / Math.Max(1, window.Size.Y);
            Matrix4X4<float> projectionMatrix = Matrix4X4.CreatePerspectiveFieldOfView(FieldOfViewRad, aspectRatio, NearPlane, FarPlane);

            SetMatrix(viewMatrix, ViewMatrixUniform);
            SetMatrix(projectionMatrix, ProjectionMatrixUniform);

            SetUniform3(LightColor, LightColorUniform);
            SetUniform3(LightPosition, LightPositionUniform);
            SetUniform3(new Vector3(cameraDescriptor.Position.X, cameraDescriptor.Position.Y, cameraDescriptor.Position.Z), ViewPosUniform);
            SetUniform1(DefaultShininess, ShininessUniform);
            SetUniform3(FogColor, FogColorUniform);
            SetUniform1(FogDensity, FogDensityUniform);
            SetUniform1Int(0, IsSkyboxUniform);

            SetModelMatrix(Matrix4X4<float>.Identity);
            BindTextureIfAvailable(terrain);
            terrain.Draw();

            SetModelMatrix(submarine.GetModelMatrix());
            BindTextureIfAvailable(submarineMesh);
            submarineMesh.Draw();

            if (skybox != null && skybox.Texture.HasValue)
            {
                Gl.Uniform1(Gl.GetUniformLocation(program, IsSkyboxUniform), 1);
                SetModelMatrix(Matrix4X4.CreateTranslation(cameraDescriptor.Position));
                Gl.ActiveTexture(TextureUnit.Texture0);
                Gl.BindTexture(TextureTarget.Texture2D, skybox.Texture.Value);
                Gl.Uniform1(Gl.GetUniformLocation(program, TextureUniform), 0);
                skybox.Draw();
                Gl.Uniform1(Gl.GetUniformLocation(program, IsSkyboxUniform), 0);
            }

            ImGui.Begin("Submarine Test", ImGuiWindowFlags.AlwaysAutoResize);
            ImGui.Text($"Camera: {cameraDescriptor.Mode} (switch: C)");
            ImGui.Text($"Position: X={submarine.Position.X:F1}, Y={submarine.Position.Y:F1}, Z={submarine.Position.Z:F1}");
            ImGui.Text($"Oxigen: {submarine.Oxygen:F0} / {Submarine.MaxOxygen:F0}");
            ImGui.Text("Movement: W/A/S/D, Climb/Sink: Space/Q/E/Shift");
            ImGui.End();

            controller.Render();
        }

        private static void BindTextureIfAvailable(GlObject obj)
        {
            if (obj.Texture.HasValue)
            {
                SetUniform1Int(1, HasTextureUniform);
                Gl.ActiveTexture(TextureUnit.Texture0);
                Gl.BindTexture(TextureTarget.Texture2D, obj.Texture.Value);
                SetUniform1Int(0, TextureUniform);
            }
            else
            {
                SetUniform1Int(0, HasTextureUniform);
            }
        }

        private static GlObject CreatePlaceholderSubmarine(GL gl)
        {
            float[] vertices =
            {
                // top
                -0.6f,  0.4f,  1.2f,  0f,  1f,  0f,
                 0.6f,  0.4f,  1.2f,  0f,  1f,  0f,
                 0.6f,  0.4f, -1.2f,  0f,  1f,  0f,
                -0.6f,  0.4f, -1.2f,  0f,  1f,  0f,
                // bottom
                -0.6f, -0.4f,  1.2f,  0f, -1f,  0f,
                 0.6f, -0.4f,  1.2f,  0f, -1f,  0f,
                 0.6f, -0.4f, -1.2f,  0f, -1f,  0f,
                -0.6f, -0.4f, -1.2f,  0f, -1f,  0f,
            };
            float[] colors = new float[8 * 4];
            for (int i = 0; i < 8; i++)
            {
                colors[i * 4 + 0] = 0.95f;
                colors[i * 4 + 1] = 0.75f;
                colors[i * 4 + 2] = 0.10f;
                colors[i * 4 + 3] = 1.00f;
            }
            uint[] indices =
            {
                0, 1, 2,  0, 2, 3,
                4, 6, 5,  4, 7, 6,
                0, 4, 5,  0, 5, 1,
                1, 5, 6,  1, 6, 2,
                2, 6, 7,  2, 7, 3,
                3, 7, 4,  3, 4, 0
            };
            return GlObject.CreateGlObjectFromDescriptions(gl, vertices, colors, indices);
        }

        private static unsafe void SetModelMatrix(Matrix4X4<float> modelMatrix)
        {
            SetMatrix(modelMatrix, ModelMatrixUniform);

            var noTrans = new Matrix4X4<float>(modelMatrix.Row1, modelMatrix.Row2, modelMatrix.Row3, modelMatrix.Row4);
            noTrans.M41 = 0; noTrans.M42 = 0; noTrans.M43 = 0; noTrans.M44 = 1;
            Matrix4X4.Invert(noTrans, out Matrix4X4<float> modelInv);
            Matrix3X3<float> normalMatrix = new(Matrix4X4.Transpose(modelInv));

            int location = Gl.GetUniformLocation(program, NormalMatrixUniform);
            if (location != -1)
                Gl.UniformMatrix3(location, 1, false, (float*)&normalMatrix);
        }

        private static unsafe void SetMatrix(Matrix4X4<float> matrix, string uniformName)
        {
            int location = Gl.GetUniformLocation(program, uniformName);
            if (location != -1)
                Gl.UniformMatrix4(location, 1, false, (float*)&matrix);
        }

        private static void SetUniform3(Vector3 value, string uniformName)
        {
            int location = Gl.GetUniformLocation(program, uniformName);
            if (location != -1)
                Gl.Uniform3(location, value);
        }

        private static void SetUniform1(float value, string uniformName)
        {
            int location = Gl.GetUniformLocation(program, uniformName);
            if (location != -1)
                Gl.Uniform1(location, value);
        }

        private static void SetUniform1Int(int value, string uniformName)
        {
            int location = Gl.GetUniformLocation(program, uniformName);
            if (location != -1)
                Gl.Uniform1(location, value);
        }

        private static string GetEmbeddedResourceString(string resourceName)
        {
            string fullName = Assembly.GetExecutingAssembly().GetName().Name + "." + resourceName;
            using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(fullName);
            if (stream == null)
                throw new FileNotFoundException($"Resource cannot be found: {fullName}");
            using StreamReader reader = new(stream);
            return reader.ReadToEnd();
        }

        private static uint CreateShaderProgram(string vertexPath, string fragmentPath)
        {
            uint vshader = Gl.CreateShader(ShaderType.VertexShader);
            Gl.ShaderSource(vshader, GetEmbeddedResourceString(vertexPath));
            Gl.CompileShader(vshader);
            Gl.GetShader(vshader, ShaderParameterName.CompileStatus, out int vStatus);
            if (vStatus != (int)GLEnum.True)
                throw new Exception("Vertex shader error: " + Gl.GetShaderInfoLog(vshader));

            uint fshader = Gl.CreateShader(ShaderType.FragmentShader);
            Gl.ShaderSource(fshader, GetEmbeddedResourceString(fragmentPath));
            Gl.CompileShader(fshader);
            Gl.GetShader(fshader, ShaderParameterName.CompileStatus, out int fStatus);
            if (fStatus != (int)GLEnum.True)
                throw new Exception("Fragment shader error: " + Gl.GetShaderInfoLog(fshader));

            uint prog = Gl.CreateProgram();
            Gl.AttachShader(prog, vshader);
            Gl.AttachShader(prog, fshader);
            Gl.LinkProgram(prog);
            Gl.GetProgram(prog, GLEnum.LinkStatus, out int status);
            if (status == 0)
                throw new Exception("Shader link error: " + Gl.GetProgramInfoLog(prog));

            Gl.DetachShader(prog, vshader);
            Gl.DetachShader(prog, fshader);
            Gl.DeleteShader(vshader);
            Gl.DeleteShader(fshader);
            return prog;
        }

        private static void Window_Closing()
        {
            terrain?.Dispose();
            submarineMesh?.Dispose();
            skybox?.Dispose();
            Gl.DeleteProgram(program);
        }
    }
}