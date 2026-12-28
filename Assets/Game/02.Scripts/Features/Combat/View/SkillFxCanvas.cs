using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// One camera-facing mesh for all 1-1 skill marks. One drawing unit spans 100 pixels at 540p.
public sealed class SkillFxCanvas : IDisposable
{
    internal const float ViewHeight = 5.4f;
    private readonly List<Vector3> _vertices = new(1024);
    private readonly List<Color32> _colors = new(1024);
    private readonly List<int> _indices = new(3072);
    private readonly GameObject _object;
    private readonly MeshRenderer _renderer;
    private readonly Mesh _mesh;
    private PerspectiveFrame _frame;

    public SkillFxCanvas(Material material)
    {
        _object = new GameObject("Skill effects", typeof(MeshFilter), typeof(MeshRenderer));
        _mesh = new Mesh { name = "Skill effects" };
        _mesh.MarkDynamic();
        _object.GetComponent<MeshFilter>().sharedMesh = _mesh;
        _renderer = _object.GetComponent<MeshRenderer>();
        _renderer.sharedMaterial = material;
        // Projectiles have order 50, health bars begin at 55.
        _renderer.sortingOrder = 51;
        _renderer.shadowCastingMode = ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        _renderer.enabled = false;
    }

    public void Begin(PerspectiveFrame frame)
    {
        _frame = frame;
        float depth = frame.Near + .25f;
        _object.transform.SetPositionAndRotation(frame.Position + frame.Forward * depth, frame.Rotation);
        _object.transform.localScale = Vector3.one * (depth * frame.Height / (frame.FocalPixels * ViewHeight));
        _vertices.Clear();
        _indices.Clear();
        _colors.Clear();
    }

    public Vector2 Project(Vector3 world)
    {
        var pixel = (Vector2)_frame.Project(world);
        var center = new Vector2(_frame.Height * _frame.Aspect, _frame.Height) * .5f;
        return (pixel - center) * (ViewHeight / _frame.Height);
    }

    public void End()
    {
        _renderer.enabled = _vertices.Count > 0;
        if (!_renderer.enabled) return;
        _mesh.Clear(false);
        if (_vertices.Count > ushort.MaxValue && _mesh.indexFormat != IndexFormat.UInt32)
            _mesh.indexFormat = IndexFormat.UInt32;
        _mesh.SetVertices(_vertices);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_indices, 0);
    }

    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        int i = _vertices.Count;
        Vertex(a, color);
        Vertex(b, color);
        Vertex(c, color);
        Face(i, i + 1, i + 2);
    }

    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        int i = _vertices.Count;
        Vertex(a, color);
        Vertex(b, color);
        Vertex(c, color);
        Vertex(d, color);
        Face(i, i + 1, i + 2);
        Face(i, i + 2, i + 3);
    }

    public void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 side = Vector2.Perpendicular(b - a).normalized * (.5f * width);
        Quad(a + side, b + side, b - side, a - side, color);
    }

    public void Ring(Vector2 center, float radius, float width, Color color) =>
        Arc(center, radius, 0, 360, width, color);

    public void Arc(Vector2 center, float radius, float startDegrees, float sweepDegrees, float width, Color color)
    {
        if (radius <= 0 || width <= 0 || sweepDegrees == 0) return;
        int segments = Segments(radius, sweepDegrees);
        float inner = Mathf.Max(0, radius - width * .5f);
        float outer = radius + width * .5f;
        for (int j = 0; j <= segments; j++)
        {
            float angle = (startDegrees + sweepDegrees * j / segments) * Mathf.Deg2Rad;
            var ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            int i = _vertices.Count;
            Vertex(center + ray * inner, color);
            Vertex(center + ray * outer, color);
            if (j == 0) continue;
            Face(i - 2, i - 1, i + 1);
            Face(i - 2, i + 1, i);
        }
    }

    public void Disc(Vector2 center, float radius, Color color) => Fan(center, Vector2.one * radius, color, color);

    public void Glow(Vector2 center, float radius, Color color)
        => Glow(center, Vector2.one * radius, color);

    public void Glow(Vector2 center, Vector2 radii, Color color)
    {
        var rim = color;
        rim.a = 0;
        Fan(center, radii, color, rim);
    }

    // Tapered quadratic stroke. A narrow hot edge and a much wider falloff
    // share vertices, so crossing strokes need no extra material or draw pass.
    internal void LightStroke(Vector2 start, Vector2 bend, Vector2 end, float width, Color hot, Color halo)
    {
        var clear = halo;
        clear.a = 0;
        const int steps = 10;
        for (int i = 0; i <= steps; i++)
        {
            float u = i / (float)steps;
            var a = Vector2.Lerp(start, bend, u);
            var b = Vector2.Lerp(bend, end, u);
            var p = Vector2.Lerp(a, b, u);
            var offset = Vector2.Perpendicular(b - a).normalized * (width * 4 * u * (1 - u));
            int row = _vertices.Count;
            Vertex(p - offset * 3.6f, clear);
            Vertex(p - offset, halo);
            Vertex(p, hot);
            Vertex(p + offset * .55f, halo);
            Vertex(p + offset * 2.2f, clear);
            if (i == 0)
            {
                continue;
            }
            for (int k = row; k < row + 4; k++)
            {
                Face(k - 5, k, k + 1);
                Face(k - 5, k + 1, k - 4);
            }
        }
    }

    private void Fan(Vector2 center, Vector2 radii, Color core, Color rim)
    {
        if (radii.x <= 0 || radii.y <= 0) return;
        int segments = Segments(Mathf.Max(radii.x, radii.y), 360);
        int origin = _vertices.Count;
        Vertex(center, core);
        for (int j = 0; j < segments; j++)
        {
            float angle = 2 * Mathf.PI * j / segments;
            Vertex(center + new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y), rim);
            Face(origin, origin + 1 + j, origin + 1 + (j + 1) % segments);
        }
    }

    private static int Segments(float radius, float sweep)
    {
        int fullCircle = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(radius) * 36), 12, 96);
        return Mathf.Max(2, Mathf.CeilToInt(fullCircle * Mathf.Abs(sweep) / 360f));
    }

    private void Vertex(Vector2 point, Color color)
    {
        _vertices.Add(point);
        _colors.Add(color);
    }

    private void Face(int a, int b, int c)
    {
        _indices.Add(a);
        _indices.Add(b);
        _indices.Add(c);
    }

    public void Dispose()
    {
        if (Application.isPlaying)
        {
            UnityEngine.Object.Destroy(_mesh);
            UnityEngine.Object.Destroy(_object);
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(_mesh);
            UnityEngine.Object.DestroyImmediate(_object);
        }
    }
}
