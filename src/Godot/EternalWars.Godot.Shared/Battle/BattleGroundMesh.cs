using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One continuous surface, including the flat tactical field. The material uses world UVs.</summary>
internal static class BattleGroundMesh
{
    public static ArrayMesh Build(BattleRelief land, Material material)
    {
        var columns = land.X.Count;
        var rows = land.Z.Count;
        var points = new Vector3[columns * rows];
        var normals = new Vector3[points.Length];
        var tangents = new float[points.Length * 4];
        var indices = new int[(columns - 1) * (rows - 1) * 6];
        var index = 0;
        for (var j = 0; j < rows; j++)
        for (var i = 0; i < columns; i++)
        {
            var n = j * columns + i;
            points[n] = new(land.X[i], land[i, j], land.Z[j]);
            var left = Math.Max(0, i - 1);
            var right = Math.Min(columns - 1, i + 1);
            var far = Math.Max(0, j - 1);
            var near = Math.Min(rows - 1, j + 1);
            var dx = (land[right, j] - land[left, j]) / (land.X[right] - land.X[left]);
            var dz = (land[i, near] - land[i, far]) / (land.Z[near] - land.Z[far]);
            normals[n] = new Vector3(-dx, 1, -dz).Normalized();
            var tangent = new Vector3(1, dx, 0).Normalized();
            tangents[n * 4] = tangent.X;
            tangents[n * 4 + 1] = tangent.Y;
            tangents[n * 4 + 3] = -1;

            if (i == columns - 1 || j == rows - 1) continue;
            // Same diagonal as BattleRelief.HeightAt.
            indices[index++] = n;
            indices[index++] = n + 1;
            indices[index++] = n + columns;
            indices[index++] = n + 1;
            indices[index++] = n + columns + 1;
            indices[index++] = n + columns;
        }

        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Tangent] = tangents;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }
}
