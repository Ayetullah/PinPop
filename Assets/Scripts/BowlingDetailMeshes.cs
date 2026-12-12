using System.Collections.Generic;
using UnityEngine;

namespace PinPop
{
    internal static class BowlingDetailMeshes
    {
        static Mesh fingerHole;

        // These inserts cover only a few screen pixels in the gameplay camera.
        // The ball body and its collider keep the original sphere geometry.
        public static Mesh FingerHole => fingerHole != null ? fingerHole : fingerHole = MakeFingerHole();

        static Mesh MakeFingerHole()
        {
            const int slices = 16, rings = 8;
            var vertices = new Vector3[(rings+1)*slices];
            var normals = new Vector3[vertices.Length];
            var triangles = new List<int>(slices*(rings-1)*6);
            for (int ring = 0; ring <= rings; ring++)
            {
                float polar = ring*Mathf.PI/rings;
                float radius = ring == 0 || ring == rings ? 0 : Mathf.Sin(polar);
                for (int slice=0;slice<slices;slice++)
                {
                    float azimuth = slice*2*Mathf.PI/slices;
                    int index = ring*slices+slice;
                    normals[index] = new Vector3(radius*Mathf.Cos(azimuth),Mathf.Cos(polar),radius*Mathf.Sin(azimuth));
                    vertices[index] = normals[index]*.5f;
                    if (ring == rings) continue;
                    int next = ring*slices+(slice+1)%slices;
                    if (ring != 0)
                    {
                        triangles.Add(index);
                        triangles.Add(next);
                        triangles.Add(index+slices);
                    }
                    if (ring != rings-1)
                    {
                        triangles.Add(next);
                        triangles.Add(next+slices);
                        triangles.Add(index+slices);
                    }
                }
            }

            var mesh = new Mesh { name = "Shared bowling finger-hole insert", vertices = vertices, normals = normals };
            mesh.SetTriangles(triangles,0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
