using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lupinechecker.Menu
{
    internal sealed class PlayerHighlight
    {
        private const float RelativeThickness = 0.012f;
        private const int RingPoints = 40;

        private readonly Dictionary<Mesh, Mesh?> _outlines = new Dictionary<Mesh, Mesh?>();
        private SkinnedMeshRenderer? _body;
        private Mesh? _bodyMesh;
        private SkinnedMeshRenderer? _outline;
        private LineRenderer? _ring;
        private Material? _material;

        public void Update(TrackedPlayer? player, Color color)
        {
            VRRig? rig = player?.Rig;
            SkinnedMeshRenderer? body = rig != null && rig.gameObject.activeInHierarchy && rig.bodyRenderer != null
                ? rig.bodyRenderer.ActiveBody
                : null;
            if (rig == null || body == null || body.sharedMesh == null)
            {
                Hide();
                return;
            }

            if (_body != body || _bodyMesh != body.sharedMesh || _outline == null)
            {
                RemoveOutline();
                _body = body;
                _bodyMesh = body.sharedMesh;
                CreateOutline(body, _bodyMesh);
            }

            if (_outline != null)
            {
                _outline.enabled = body.enabled;
                SetColor(color);
                if (_ring != null)
                    _ring.enabled = false;
            }
            else
            {
                DrawRing(rig, color);
            }
        }

        public void Hide()
        {
            RemoveOutline();
            if (_ring != null)
                _ring.enabled = false;
        }

        public void Destroy()
        {
            RemoveOutline();
            if (_ring != null)
                Object.Destroy(_ring.gameObject);
            if (_material != null)
                Object.Destroy(_material);
            foreach (Mesh? mesh in _outlines.Values)
            {
                if (mesh != null)
                    Object.Destroy(mesh);
            }

            _outlines.Clear();
        }

        private void CreateOutline(SkinnedMeshRenderer body, Mesh mesh)
        {
            if (!_outlines.TryGetValue(mesh, out Mesh? outlineMesh))
            {
                try
                {
                    outlineMesh = mesh.isReadable ? CreateOutlineMesh(mesh) : null;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Lupinechecker] Using a ring instead of an outline: {e.Message}");
                }

                _outlines[mesh] = outlineMesh;
            }

            if (outlineMesh == null)
                return;

            var holder = new GameObject("Lupinechecker Highlight") { layer = body.gameObject.layer };
            holder.transform.SetParent(body.transform, false);
            _outline = holder.AddComponent<SkinnedMeshRenderer>();
            _outline.sharedMesh = outlineMesh;
            _outline.bones = body.bones;
            _outline.rootBone = body.rootBone;
            _outline.localBounds = body.localBounds;
            _outline.shadowCastingMode = ShadowCastingMode.Off;
            _outline.receiveShadows = false;
        }

        private static Mesh? CreateOutlineMesh(Mesh source)
        {
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            if (vertices.Length == 0 || normals.Length != vertices.Length)
                return null;

            var outline = new Mesh
            {
                indexFormat = source.indexFormat,
                vertices = OutlineMesh.Expand(vertices, normals, source.bounds.size.magnitude * RelativeThickness),
                normals = normals,
                boneWeights = source.boneWeights,
                bindposes = source.bindposes
            };
            outline.triangles = OutlineMesh.TurnInsideOut(source.triangles);
            return outline;
        }

        private void SetColor(Color color)
        {
            if (_material == null)
            {
                _material = new Material(Shapes.GetMaterial(color));
                Shader shader = _material.shader;
                for (int i = 0; i < shader.GetPropertyCount(); i++)
                {
                    string name = shader.GetPropertyName(i);
                    if (name == "_Cull" || name == "_CullMode")
                        _material.SetFloat(name, (float)CullMode.Back);
                }
            }

            Shapes.Tint(_material, color);
            _outline!.sharedMaterial = _material;
        }

        private void DrawRing(VRRig rig, Color color)
        {
            if (_ring == null)
            {
                _ring = new GameObject("Lupinechecker Ring").AddComponent<LineRenderer>();
                Object.DontDestroyOnLoad(_ring.gameObject);
                _ring.loop = true;
                _ring.positionCount = RingPoints;
            }

            float scale = rig.scaleFactor;
            Vector3 center = rig.headMesh.transform.position + Vector3.down * (0.2f * scale);
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = i * Mathf.PI * 2f / RingPoints;
                _ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (0.4f * scale));
            }

            _ring.startWidth = _ring.endWidth = 0.025f * scale;
            _ring.sharedMaterial = Shapes.GetMaterial(color);
            _ring.enabled = true;
        }

        private void RemoveOutline()
        {
            if (_outline != null)
                Object.Destroy(_outline.gameObject);
            _outline = null;
            _body = null;
            _bodyMesh = null;
        }
    }
}
