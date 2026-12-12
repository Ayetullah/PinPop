#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace PinPop
{
    // The cart pins share one regular lathe grid. Preserve its authored position,
    // normals and UV seam by taking regularly spaced rings and slices from that grid.
    internal static class WorldMeshBake
    {
        const int SourceSlices = 64;
        const int SourceRings = 96;

        public static void PackIndices(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = mesh.uv;
            var colors = mesh.colors;
            bool hasNormals = normals.Length == vertices.Length;
            bool hasUv = uv.Length == vertices.Length;
            bool hasColors = colors.Length == vertices.Length;
            var compactVertices = new List<Vector3>(vertices.Length);
            var compactNormals = new List<Vector3>();
            var compactUv = new List<Vector2>();
            var compactColors = new List<Color>();
            var vertexLookup = new Dictionary<(Vector3,Vector3,Vector2,Color),int>(vertices.Length);
            var remap = new int[vertices.Length];
            for (int index = 0; index < vertices.Length; index++)
            {
                var vertex = (vertices[index], hasNormals ? normals[index] : default,
                    hasUv ? uv[index] : default, hasColors ? colors[index] : default);
                if (!vertexLookup.TryGetValue(vertex,out int target))
                {
                    target = compactVertices.Count;
                    vertexLookup.Add(vertex,target);
                    compactVertices.Add(vertex.Item1);
                    if (hasNormals) compactNormals.Add(vertex.Item2);
                    if (hasUv) compactUv.Add(vertex.Item3);
                    if (hasColors) compactColors.Add(vertex.Item4);
                }
                remap[index] = target;
            }

            var submeshes = new List<int>[mesh.subMeshCount];
            for (int part = 0; part < submeshes.Length; part++)
            {
                int[] source = mesh.GetIndices(part);
                var kept = submeshes[part] = new List<int>(source.Length);
                for (int index = 0; index < source.Length; index += 3)
                {
                    int a = source[index], b = source[index+1], c = source[index+2];
                    var ab = vertices[b]-vertices[a];
                    var ac = vertices[c]-vertices[a];
                    if (Vector3.Cross(ab,ac).Equals(Vector3.zero)) continue;
                    kept.Add(remap[a]);
                    kept.Add(remap[b]);
                    kept.Add(remap[c]);
                }
            }

            if (compactVertices.Count < vertices.Length)
            {
                mesh.Clear();
                mesh.SetVertices(compactVertices);
                if (hasNormals) mesh.SetNormals(compactNormals);
                if (hasUv) mesh.SetUVs(0,compactUv);
                if (hasColors) mesh.SetColors(compactColors);
            }
            if (compactVertices.Count <= ushort.MaxValue)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.subMeshCount = submeshes.Length;
            for (int part = 0; part < submeshes.Length; part++)
                mesh.SetTriangles(submeshes[part],part,false);
        }

        public static void CompactCartPin(Mesh mesh)
        {
            if (mesh.vertexCount != (SourceSlices+1)*(SourceRings+1)
                || mesh.subMeshCount != 1 || mesh.GetIndexCount(0) != SourceSlices*SourceRings*6)
                return;

            var positions = mesh.vertices;
            var sourceNormals = mesh.normals;
            var sourceUv = mesh.uv;
            if (sourceUv.Length != positions.Length || sourceNormals.Length != positions.Length
                || sourceUv[SourceRings] != new Vector2(0,1) || mesh.colors.Length != 0)
                return;

            const int sliceStride=2, ringStride=3;
            const int slices = SourceSlices/sliceStride, rings = SourceRings/ringStride;
            var vertices = new Vector3[(slices+1)*(rings+1)];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new List<int>(slices*rings*6);
            for (int slice = 0; slice <= slices; slice++)
            for (int ring = 0; ring <= rings; ring++)
            {
                int source = slice*sliceStride*(SourceRings+1)+ring*ringStride;
                int next = slice*(rings+1)+ring;
                vertices[next]=positions[source];
                normals[next]=sourceNormals[source];
                uv[next]=sourceUv[source];

                if (slice == slices || ring == rings) continue;
                int neighbor = next+rings+1;
                indices.Add(next); indices.Add(next+1); indices.Add(neighbor);
                if (ring == rings-1) continue;
                indices.Add(neighbor+1); indices.Add(neighbor); indices.Add(next+1);
            }

            mesh.Clear();
            mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices=vertices;
            mesh.normals=normals;
            mesh.uv=uv;
            mesh.SetTriangles(indices,0);
        }
    }
}
#endif
