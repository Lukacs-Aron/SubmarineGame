using Silk.NET.Maths;
using Silk.NET.OpenGL;
using StbImageSharp;
using System.Globalization;

namespace SubmarineGame
{
    internal static class ObjResourceReader
    {
        public static GlObject CreateObjectFromResource(
            GL gl,
            string objFileName,
            float[] faceColor,
            string? textureFileName = null,
            float targetSize = 2.0f)
        {
            List<float[]> objVertices = new();
            List<float[]> objTexCoords = new();
            List<float[]> objNormals = new();
            List<int[]> objFaces = new();
            List<int[]> objFaceTex = new();
            List<int[]> objFaceNormals = new();

            string fullResourceName = "SubmarineGame.Resources." + objFileName;
            using (Stream? objStream = typeof(ObjResourceReader).Assembly.GetManifestResourceStream(fullResourceName))
            {
                if (objStream == null)
                    throw new FileNotFoundException($"Obj model cannot be found: {fullResourceName}");

                using StreamReader objReader = new(objStream);
                while (!objReader.EndOfStream)
                {
                    var line = objReader.ReadLine();
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
                        continue;

                    line = line.Trim();
                    int spaceIndex = line.IndexOf(' ');
                    if (spaceIndex == -1) continue;

                    var classifier = line.Substring(0, spaceIndex);
                    var data = line.Substring(spaceIndex + 1).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

                    switch (classifier)
                    {
                        case "v":
                            objVertices.Add(new[]
                            {
                                float.Parse(data[0], CultureInfo.InvariantCulture),
                                float.Parse(data[1], CultureInfo.InvariantCulture),
                                float.Parse(data[2], CultureInfo.InvariantCulture)
                            });
                            break;

                        case "vt":
                            objTexCoords.Add(new[]
                            {
                                float.Parse(data[0], CultureInfo.InvariantCulture),
                                1.0f - float.Parse(data[1], CultureInfo.InvariantCulture)
                            });
                            break;

                        case "vn":
                            objNormals.Add(new[]
                            {
                                float.Parse(data[0], CultureInfo.InvariantCulture),
                                float.Parse(data[1], CultureInfo.InvariantCulture),
                                float.Parse(data[2], CultureInfo.InvariantCulture)
                            });
                            break;

                        case "f":
                            for (int i = 1; i < data.Length - 1; i++)
                            {
                                string[] tri = { data[0], data[i], data[i + 1] };
                                int[] face = new int[3];
                                int[] fTex = new int[3];
                                int[] fNorm = new int[3];

                                for (int k = 0; k < 3; k++)
                                {
                                    var parts = tri[k].Split('/');
                                    face[k] = int.Parse(parts[0]);
                                    if (parts.Length >= 2 && !string.IsNullOrEmpty(parts[1]))
                                        fTex[k] = int.Parse(parts[1]);
                                    if (parts.Length >= 3 && !string.IsNullOrEmpty(parts[2]))
                                        fNorm[k] = int.Parse(parts[2]);
                                }

                                objFaces.Add(face);
                                objFaceTex.Add(fTex);
                                objFaceNormals.Add(fNorm);
                            }
                            break;
                    }
                }
            }

            float minX = objVertices.Min(v => v[0]), maxX = objVertices.Max(v => v[0]);
            float minY = objVertices.Min(v => v[1]), maxY = objVertices.Max(v => v[1]);
            float minZ = objVertices.Min(v => v[2]), maxZ = objVertices.Max(v => v[2]);

            float centerX = (minX + maxX) / 2f;
            float centerY = (minY + maxY) / 2f;
            float centerZ = (minZ + maxZ) / 2f;
            float maxExtent = Math.Max(maxX - minX, Math.Max(maxY - minY, maxZ - minZ));
            float scaleFactor = maxExtent > 0 ? targetSize / maxExtent : 1f;

            foreach (var v in objVertices)
            {
                v[0] = (v[0] - centerX) * scaleFactor;
                v[1] = (v[1] - centerY) * scaleFactor;
                v[2] = (v[2] - centerZ) * scaleFactor;
            }

            bool hasTex = textureFileName != null;
            List<float> glVertices = new();
            List<float> glColors = new();
            List<uint> glIndices = new();
            Dictionary<string, uint> vertexCache = new();

            for (int f = 0; f < objFaces.Count; f++)
            {
                var face = objFaces[f];
                var fTex = objFaceTex[f];
                var fNorm = objFaceNormals[f];

                var va = objVertices[face[0] - 1];
                var vb = objVertices[face[1] - 1];
                var vc = objVertices[face[2] - 1];

                var a = new Vector3D<float>(va[0], va[1], va[2]);
                var b = new Vector3D<float>(vb[0], vb[1], vb[2]);
                var c = new Vector3D<float>(vc[0], vc[1], vc[2]);
                var calcNormal = Vector3D.Normalize(Vector3D.Cross(b - a, c - a));

                for (int i = 0; i < 3; i++)
                {
                    var v = objVertices[face[i] - 1];
                    Vector3D<float> n = fNorm[i] > 0 && fNorm[i] <= objNormals.Count
                        ? Vector3D.Normalize(new Vector3D<float>(
                            objNormals[fNorm[i] - 1][0],
                            objNormals[fNorm[i] - 1][1],
                            objNormals[fNorm[i] - 1][2]))
                        : calcNormal;

                    float u = 0f, tv = 0f;
                    if (hasTex && fTex[i] > 0 && fTex[i] <= objTexCoords.Count)
                    {
                        u = objTexCoords[fTex[i] - 1][0];
                        tv = objTexCoords[fTex[i] - 1][1];
                    }

                    string key = hasTex ? $"{face[i]}/{fTex[i]}/{fNorm[i]}" : $"{face[i]}//{fNorm[i]}";
                    if (!vertexCache.TryGetValue(key, out uint idx))
                    {
                        glVertices.Add(v[0]); glVertices.Add(v[1]); glVertices.Add(v[2]);
                        glVertices.Add(n.X); glVertices.Add(n.Y); glVertices.Add(n.Z);
                        if (hasTex)
                        {
                            glVertices.Add(u);
                            glVertices.Add(tv);
                        }
                        glColors.AddRange(faceColor);

                        idx = (uint)vertexCache.Count;
                        vertexCache[key] = idx;
                    }

                    glIndices.Add(idx);
                }
            }

            ImageResult? textureImage = hasTex ? GlObject.ReadTextureImage(textureFileName!) : null;
            return GlObject.CreateGlObjectFromDescriptions(gl, glVertices.ToArray(), glColors.ToArray(), glIndices.ToArray(), textureImage);
        }
    }
}