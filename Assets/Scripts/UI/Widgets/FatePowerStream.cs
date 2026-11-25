using UnityEngine;
using UnityEngine.UI;

/// <summary>从命运结晶流向主动技能的循环流光，不接收点击。</summary>
public sealed class FatePowerStream : MaskableGraphic
{
    private RectTransform origin;
    private Button destination;
    private bool charged;
    private float clock;
    private bool running;

    public void Bind(RectTransform crystal, Button skill)
    {
        origin = crystal;
        destination = skill;
        raycastTarget = false;
    }

    public void SetCharged(bool value) { charged = value; }

    private void LateUpdate()
    {
        bool visible = charged && origin != null && destination != null
            && destination.isActiveAndEnabled && destination.IsInteractable();
        if (!visible)
        {
            if (running) { running = false; clock = 0; SetVerticesDirty(); }
            return;
        }
        running = true;
        clock += Time.deltaTime;
        SetVerticesDirty();
    }

    protected override void OnDisable()
    {
        running = false;
        clock = 0;
        base.OnDisable();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!running || origin == null || destination == null) return;
        var button = destination.transform as RectTransform;
        if (button == null) return;
        Vector2 from = rectTransform.InverseTransformPoint(origin.TransformPoint(origin.rect.center));
        for (int stream = 0; stream < 3; stream++)
        {
            float age = clock - stream * .28f;
            if (age < 0) continue;
            float head = Mathf.Repeat(age, 1.18f) / .88f;
            if (head >= 1) continue;
            // 每次发射固定一个新落点，飞行过程中不改变目标。
            int shot = Mathf.FloorToInt(age / 1.18f) * 3 + stream;
            float x = Mathf.Lerp(.12f, .88f, Scatter(shot * 3 + 1));
            Vector2 to = rectTransform.InverseTransformPoint(button.TransformPoint(new Vector3(
                Mathf.Lerp(button.rect.xMin, button.rect.xMax, x),
                button.rect.yMax + 2)));
            float bend = Mathf.Lerp(35, 75, Scatter(shot * 3 + 3)) * (shot % 2 == 0 ? 1 : -1);
            for (int part = 0; part < 12; part++)
            {
                float a = head - .30f + part * .025f;
                float b = a + .025f;
                if (b <= 0 || a >= 1) continue;
                Vector2 start = Point(from, to, Mathf.Clamp01(a), bend);
                Vector2 end = Point(from, to, Mathf.Clamp01(b), bend);
                float strength = (part + 1) / 12f;
                Segment(mesh, start, end, 3.5f * strength, new Color(.65f, .37f, 1, strength * .65f));
                Segment(mesh, start, end, 1.3f * strength, new Color(1, .88f, .62f, strength));
            }
            if (head >= 0 && head <= 1)
            {
                Vector2 tip = Point(from, to, head, bend);
                Segment(mesh, tip - Vector2.up * 2, tip + Vector2.up * 2, 3, new Color(1, .94f, .77f));
            }
        }
    }

    private static Vector2 Point(Vector2 from, Vector2 to, float t, float bend)
    {
        // 控制点始终抬到两端上方，左右弯曲也不会把轨迹压进按钮。
        // 二次贝塞尔曲线位于三个控制点的凸包内，因此全程不低于落点。
        Vector2 control = new Vector2((from.x + to.x) * .5f + bend,
            Mathf.Max(from.y, to.y) + Mathf.Abs(bend) * .55f);
        float remaining = 1 - t;
        return remaining * remaining * from + 2 * remaining * t * control + t * t * to;
    }

    private static float Scatter(int seed)
    {
        return Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.5453f, 1);
    }

    private static void Segment(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
    {
        Vector2 direction = (to - from).normalized;
        Vector2 side = new Vector2(-direction.y, direction.x) * width * .5f;
        int first = mesh.currentVertCount;
        mesh.AddVert(from - side, tint, Vector2.zero);
        mesh.AddVert(from + side, tint, Vector2.zero);
        mesh.AddVert(to + side, tint, Vector2.zero);
        mesh.AddVert(to - side, tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
