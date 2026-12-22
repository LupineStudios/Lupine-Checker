using System.Collections.Generic;
using UnityEngine;

namespace Lupinechecker.Menu
{
    public static class OutlineMesh
    {
        public static Vector3[] Expand(Vector3[] vertices, Vector3[] normals, float distance)
        {
            var directions = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < vertices.Length; i++)
            {
                directions.TryGetValue(vertices[i], out Vector3 sum);
                directions[vertices[i]] = sum + normals[i];
            }

            var result = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                result[i] = vertices[i] + directions[vertices[i]].normalized * distance;
            return result;
        }

        public static int[] TurnInsideOut(int[] triangles)
        {
            var result = new int[triangles.Length];
            for (int i = 0; i < triangles.Length; i += 3)
            {
                result[i] = triangles[i];
                result[i + 1] = triangles[i + 2];
                result[i + 2] = triangles[i + 1];
            }

            return result;
        }
    }
}
