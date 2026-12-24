using System.Collections.Generic;
using UnityEngine;

namespace Fermata
{
    /// <summary>바닥(XZ)에 놓이는 부채꼴·초승달 메시를 만든다. 각도는 +X 기준 반시계 방향(도).</summary>
    public static class ArcMesh
    {
        static readonly List<Vector3> vertices = new List<Vector3>();
        static readonly List<int> triangles = new List<int>();

        public static Mesh Create(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            return mesh;
        }

        /// <param name="crescent">true면 양 끝이 뾰족한 초승달, false면 두께가 일정한 부채꼴</param>
        public static void Fill(Mesh mesh, float inner, float outer, float fromDeg, float toDeg, bool crescent)
        {
            int segments = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(toDeg - fromDeg) / 5f), 2, 72);
            vertices.Clear();
            triangles.Clear();
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float rad = Mathf.Lerp(fromDeg, toDeg, u) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                // to 쪽(휘두르는 끝)이 더 두껍게 보이도록 봉우리를 뒤로 민다.
                float width = crescent ? Mathf.Sin(Mathf.PI * Mathf.Pow(u, 1.8f)) : 1f;
                vertices.Add(dir * Mathf.Lerp(outer, inner, width));
                vertices.Add(dir * outer);
                if (i == segments) break;
                int v = i * 2;
                triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
                triangles.Add(v + 2); triangles.Add(v + 1); triangles.Add(v + 3);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        public static float AngleOf(Vector3 direction) =>
            Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg;
    }
}
