using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 룰지의 강조 표시: 손으로 두른 듯한 동그라미와 휘어진 화살표를 UI 도트(기본 4단위) 격자에 맞춘 픽셀 선으로 그린다.
/// 좌표는 이 RectTransform의 로컬 좌표다. 색은 Graphic의 color.
/// </summary>
/// <remarks>
/// 선은 도트 하나 굵기이고, 대각선에서 계단이 두 겹이 되지 않게 꺾이는 도트를 뺀다(픽셀 퍼펙트).
/// 동그라미는 시작점을 조금 지나쳐 끝나서 펜으로 두른 느낌을 준다.
/// </remarks>
[RequireComponent(typeof(CanvasRenderer))]
public class PixelMarks : MaskableGraphic
{
    [Tooltip("도트 하나 크기 (캔버스 단위). UI 도트와 같은 4")]
    [SerializeField] private float dot = 4f;
    [Tooltip("동그라미가 시작점을 지나쳐 더 도는 각도 (라디안)")]
    [SerializeField] private float overshoot = 0.55f;
    [Tooltip("화살촉 날개 길이 (도트)")]
    [SerializeField] private int arrowHead = 4;

    private readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

    public float Dot => dot;

    public void Clear()
    {
        cells.Clear();
        SetVerticesDirty();
    }

    /// <summary>rect를 두르는 동그라미. 끝이 시작점을 조금 지나 바깥으로 벌어진다.</summary>
    public void AddEllipse(Rect rect)
    {
        var c = rect.center;
        float rx = rect.width / 2f, ry = rect.height / 2f;
        const float start = Mathf.PI * 1.1f; // 왼쪽 조금 아래에서 시작
        float end = start + Mathf.PI * 2f + overshoot;
        var pts = new List<Vector2>();
        int steps = Mathf.CeilToInt((rx + ry) * Mathf.PI * 2f / (dot * 0.25f)) + 8;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float a = Mathf.Lerp(start, end, t);
            // 한 바퀴를 넘긴 부분만 조금씩 바깥으로 벌려 두 줄이 겹치지 않게 한다.
            float over = Mathf.Clamp01((a - start - Mathf.PI * 2f) / overshoot);
            float grow = 1f + 0.12f * over;
            pts.Add(c + new Vector2(Mathf.Cos(a) * rx * grow, Mathf.Sin(a) * ry * grow + over * dot));
        }
        AddPath(pts);
    }

    /// <summary>from에서 to로 휘어진 화살표. bend는 길이에 대한 휨 정도 (양수면 진행 방향 왼쪽으로 부푼다).</summary>
    public void AddArrow(Vector2 from, Vector2 to, float bend)
    {
        var d = to - from;
        var normal = new Vector2(-d.y, d.x);
        var ctrl = (from + to) / 2f + normal * bend;
        var pts = new List<Vector2>();
        int steps = Mathf.CeilToInt(d.magnitude * (1f + Mathf.Abs(bend)) / (dot * 0.25f)) + 4;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float u = 1f - t;
            pts.Add(u * u * from + 2f * u * t * ctrl + t * t * to);
        }
        AddPath(pts);

        // 화살촉: 끝 방향(마지막 접선)에서 양쪽으로 35도 벌어진 짧은 선
        var dir = (to - ctrl).normalized;
        float len = arrowHead * dot;
        foreach (float sign in new[] { 1f, -1f })
        {
            var wing = (Vector2)(Quaternion.Euler(0f, 0f, sign * 145f) * dir);
            AddPath(new List<Vector2> { to, to + wing * len });
        }
    }

    // 점 목록을 도트 격자 칸으로 바꿔 잇고, 대각선 계단에서 겹치는 꺾임 도트를 뺀다.
    private void AddPath(List<Vector2> pts)
    {
        var path = new List<Vector2Int>();
        foreach (var p in pts)
        {
            var cell = new Vector2Int(Mathf.RoundToInt(p.x / dot), Mathf.RoundToInt(p.y / dot));
            if (path.Count > 0)
            {
                var last = path[path.Count - 1];
                if (last == cell) continue;
                // 샘플이 한 칸을 건너뛰면 사이를 채운다.
                while (Mathf.Abs(cell.x - last.x) > 1 || Mathf.Abs(cell.y - last.y) > 1)
                {
                    last += new Vector2Int(System.Math.Sign(cell.x - last.x), System.Math.Sign(cell.y - last.y));
                    path.Add(last);
                }
            }
            path.Add(cell);
        }
        // ㄱ자 꺾임 도트 빼기: 직전에 남긴 도트와 다음 도트가 대각선으로 붙어 있으면 지금 도트는 필요 없다.
        // (원래 경로가 아니라 남긴 도트와 비교해야 계단이 연달아 지워지지 않는다.)
        bool hasKept = false;
        var kept = Vector2Int.zero;
        for (int i = 0; i < path.Count; i++)
        {
            if (hasKept && i < path.Count - 1)
            {
                var b = path[i + 1];
                if (Mathf.Abs(kept.x - b.x) == 1 && Mathf.Abs(kept.y - b.y) == 1) continue;
            }
            cells.Add(path[i]);
            kept = path[i];
            hasKept = true;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var col = (Color32)color;
        float h = dot / 2f;
        foreach (var cell in cells)
        {
            var c = new Vector2(cell.x * dot, cell.y * dot);
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(c.x - h, c.y - h), col, Vector4.zero);
            vh.AddVert(new Vector3(c.x - h, c.y + h), col, Vector4.zero);
            vh.AddVert(new Vector3(c.x + h, c.y + h), col, Vector4.zero);
            vh.AddVert(new Vector3(c.x + h, c.y - h), col, Vector4.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
