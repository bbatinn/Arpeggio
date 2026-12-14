using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Generates stylized procedural 3D Mesh assets saved under Assets/Meshes/
    /// so every mountain ridge, sanctuary arch, crystal, blossom cluster, and slash arc
    /// has rich sculpted silhouette rather than raw Unity cubes/spheres.
    /// </summary>
    public static class ArpeggioMeshFactory
    {
        private const string MeshesDir = "Assets/Meshes";

        public static Dictionary<string, Mesh> CreateOrLoadAllMeshes()
        {
            Directory.CreateDirectory(MeshesDir);
            var dict = new Dictionary<string, Mesh>();
            dict["mountain"] = SaveMeshAsset("Mesh_MountainRidge", BuildMountainRidgeMesh());
            dict["crystal"] = SaveMeshAsset("Mesh_Crystal", BuildOctahedronCrystalMesh());
            dict["blossom"] = SaveMeshAsset("Mesh_BlossomCluster", BuildBlossomClusterMesh());
            dict["arch"] = SaveMeshAsset("Mesh_StoneArch", BuildStoneArchMesh());
            dict["slashArc"] = SaveMeshAsset("Mesh_SlashArc", BuildSlashArcMesh());
            AssetDatabase.SaveAssets();
            return dict;
        }

        private static Mesh SaveMeshAsset(string name, Mesh mesh)
        {
            string path = $"{MeshesDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.vertices = mesh.vertices;
                existing.normals = mesh.normals;
                existing.uv = mesh.uv;
                existing.triangles = mesh.triangles;
                existing.RecalculateBounds();
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh BuildMountainRidgeMesh()
        {
            var mesh = new Mesh { name = "Mesh_MountainRidge" };
            const int segsX = 24;
            const int segsZ = 4;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int z = 0; z <= segsZ; z++)
            {
                float vz = (float)z / segsZ;
                float depthProfile = Mathf.Sin(vz * Mathf.PI);
                for (int x = 0; x <= segsX; x++)
                {
                    float vx = (float)x / segsX;
                    float wx = (vx - 0.5f) * 32f;
                    float wz = (vz - 0.5f) * 8f;

                    float edgeFade = Mathf.Sin(vx * Mathf.PI);
                    float ridge = Mathf.Abs(Mathf.Sin(vx * Mathf.PI * 2.5f)) * 7.5f
                                + Mathf.PerlinNoise(vx * 4.5f + 1.3f, vz * 2f) * 6.0f;
                    float wy = ridge * edgeFade * depthProfile;
                    verts.Add(new Vector3(wx, wy, wz));
                    uvs.Add(new Vector2(vx * 3f, vz));
                }
            }

            int stride = segsX + 1;
            for (int z = 0; z < segsZ; z++)
            {
                for (int x = 0; x < segsX; x++)
                {
                    int i0 = z * stride + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildOctahedronCrystalMesh()
        {
            var mesh = new Mesh { name = "Mesh_Crystal" };
            Vector3 top = new Vector3(0f, 0.9f, 0f);
            Vector3 bot = new Vector3(0f, -0.9f, 0f);
            Vector3[] ring =
            {
                new Vector3(0.45f, 0.08f, 0f),
                new Vector3(0.22f, 0.08f, 0.40f),
                new Vector3(-0.22f, 0.08f, 0.40f),
                new Vector3(-0.45f, 0.08f, 0f),
                new Vector3(-0.22f, 0.08f, -0.40f),
                new Vector3(0.22f, 0.08f, -0.40f)
            };

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                // Flat-shaded top facet
                int baseIdx = verts.Count;
                verts.Add(top); verts.Add(ring[next]); verts.Add(ring[i]);
                uvs.Add(new Vector2(0.5f, 1f)); uvs.Add(new Vector2(1f, 0.5f)); uvs.Add(new Vector2(0f, 0.5f));
                tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);

                // Flat-shaded bottom facet
                baseIdx = verts.Count;
                verts.Add(bot); verts.Add(ring[i]); verts.Add(ring[next]);
                uvs.Add(new Vector2(0.5f, 0f)); uvs.Add(new Vector2(0f, 0.5f)); uvs.Add(new Vector2(1f, 0.5f));
                tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildBlossomClusterMesh()
        {
            var mesh = new Mesh { name = "Mesh_BlossomCluster" };
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var src = temp.GetComponent<MeshFilter>().sharedMesh;

            Vector3[] srcVerts = src.vertices;
            Vector2[] srcUvs = src.uv;
            int[] srcTris = src.triangles;
            Object.DestroyImmediate(temp);

            Vector3[] outVerts = new Vector3[srcVerts.Length];
            for (int i = 0; i < srcVerts.Length; i++)
            {
                Vector3 v = srcVerts[i];
                float n = Mathf.PerlinNoise(v.x * 2.4f + 5f, v.y * 2.4f + v.z * 2.4f);
                float bump = Mathf.Lerp(0.84f, 1.24f, n);
                outVerts[i] = new Vector3(v.x * bump * 1.15f, v.y * bump * 0.85f, v.z * bump * 1.05f);
            }

            mesh.vertices = outVerts;
            mesh.uv = srcUvs;
            mesh.triangles = srcTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildStoneArchMesh()
        {
            var mesh = new Mesh { name = "Mesh_StoneArch" };
            const int arcSegs = 12;
            const float innerR = 2.4f;
            const float outerR = 3.2f;
            const float halfDepth = 0.45f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= arcSegs; i++)
            {
                float t = (float)i / arcSegs;
                float ang = t * Mathf.PI;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                // 4 vertices per ring: inner-front, outer-front, outer-back, inner-back
                verts.Add(new Vector3(c * innerR, s * innerR, -halfDepth));
                verts.Add(new Vector3(c * outerR, s * outerR, -halfDepth));
                verts.Add(new Vector3(c * outerR, s * outerR, halfDepth));
                verts.Add(new Vector3(c * innerR, s * innerR, halfDepth));

                uvs.Add(new Vector2(t * 2f, 0f));
                uvs.Add(new Vector2(t * 2f, 1f));
                uvs.Add(new Vector2(t * 2f, 1f));
                uvs.Add(new Vector2(t * 2f, 0f));
            }

            for (int i = 0; i < arcSegs; i++)
            {
                int a = i * 4;
                int b = (i + 1) * 4;
                for (int side = 0; side < 4; side++)
                {
                    int nextSide = (side + 1) % 4;
                    tris.Add(a + side); tris.Add(b + side); tris.Add(b + nextSide);
                    tris.Add(a + side); tris.Add(b + nextSide); tris.Add(a + nextSide);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSlashArcMesh()
        {
            var mesh = new Mesh { name = "Mesh_SlashArc" };
            const int segs = 14;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float ang = Mathf.Lerp(-75f, 75f, t) * Mathf.Deg2Rad;
                float thickness = Mathf.Sin(t * Mathf.PI) * 0.55f;
                float rOuter = 1.45f;
                float rInner = rOuter - thickness;

                verts.Add(new Vector3(Mathf.Cos(ang) * rInner, Mathf.Sin(ang) * rInner, 0f));
                verts.Add(new Vector3(Mathf.Cos(ang) * rOuter, Mathf.Sin(ang) * rOuter, 0f));
                uvs.Add(new Vector2(t, 0f));
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < segs; i++)
            {
                int i0 = i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                // Double-sided crescent
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
                tris.Add(i1); tris.Add(i2); tris.Add(i3);
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
                tris.Add(i1); tris.Add(i3); tris.Add(i2);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
