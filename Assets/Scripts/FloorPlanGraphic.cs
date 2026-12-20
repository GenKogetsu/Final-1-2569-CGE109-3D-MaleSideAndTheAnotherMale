using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FloorPlanGraphic : MaskableGraphic
    {
        [SerializeField] Vector4[] segments;
        [SerializeField] Rect worldBounds;
        [SerializeField] float thickness = 1.5f;
        public Vector2 Map(Vector2 world)
        {
            var r = rectTransform.rect;
            float scale = Mathf.Min(r.width / worldBounds.width, r.height / worldBounds.height);
            return (world - worldBounds.center) * scale + r.center;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (segments == null) return;
            foreach (var line in segments)
            {
                var a = Map(new Vector2(line.x,line.y));
                var b = Map(new Vector2(line.z,line.w));
                var side = new Vector2(-(b-a).y,(b-a).x).normalized * thickness * .5f;
                int n = vh.currentVertCount;
                vh.AddVert(a-side,color,Vector2.zero);vh.AddVert(a+side,color,Vector2.zero);
                vh.AddVert(b+side,color,Vector2.zero);vh.AddVert(b-side,color,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
