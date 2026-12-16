using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ClockIcon : MaskableGraphic
    {
        [SerializeField, Range(.05f, .5f)] float radiusFraction = .43f;
        [SerializeField, Range(.01f, .5f)] float strokeFraction = .13f;
        [SerializeField, Range(8, 128)] int segments = 48;
        [SerializeField, Range(0, 1)] float minuteHandLength = .62f;
        [SerializeField, Range(0, 1)] float hourHandLength = .46f;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * radiusFraction;
            float stroke = radius * strokeFraction;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                Quad(mesh, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius,
                    center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * (radius - stroke),
                    center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius - stroke));
            }
            Line(mesh, center, center + Vector2.up * radius * minuteHandLength, stroke);
            Line(mesh, center, center + Vector2.left * radius * hourHandLength, stroke);
        }
        void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width)
        {
            Vector2 side = Vector2.Perpendicular(to - from).normalized * width * .5f;
            Quad(mesh, from - side, to - side, to + side, from + side);
        }
        void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero); mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero); mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(start, start + 2, start + 1); mesh.AddTriangle(start, start + 3, start + 2);
        }
    }
}
