using UnityEngine;

public class PathDefinition : MonoBehaviour
{
    [Tooltip("Higher = more accurate constant-speed movement")]
    public int sampleCount = 200;

    [Tooltip("Use straight lines between waypoints instead of curved spline")]
    public bool useLinear = false;

    private Transform[] _points;
    private float[] _cumulativeDistances;
    private float _totalLength;

    public float TotalLength => _totalLength;

    void Awake()
    {
        BakePath();
    }

    // Precomputes a distance lookup table so movement speed is constant
    public void BakePath()
    {
        _points = new Transform[transform.childCount];
        for (int i = 0; i < _points.Length; i++)
            _points[i] = transform.GetChild(i);

        _cumulativeDistances = new float[sampleCount + 1];
        Vector3 prev = EvaluateByT(0f);
        for (int i = 1; i <= sampleCount; i++)
        {
            Vector3 curr = EvaluateByT(i / (float)sampleCount);
            _cumulativeDistances[i] = _cumulativeDistances[i - 1] + Vector3.Distance(prev, curr);
            prev = curr;
        }
        _totalLength = _cumulativeDistances[sampleCount];
    }

    // Main API: give distance travelled → get world position
    public Vector3 GetPositionAtDistance(float distance)
    {
        if (_cumulativeDistances == null) BakePath();
        distance = Mathf.Clamp(distance, 0f, _totalLength);

        // Binary search in the lookup table
        int lo = 0, hi = sampleCount;
        while (lo < hi - 1)
        {
            int mid = (lo + hi) / 2;
            if (_cumulativeDistances[mid] < distance) lo = mid;
            else hi = mid;
        }

        float segLen = _cumulativeDistances[hi] - _cumulativeDistances[lo];
        float frac = segLen > 0f ? (distance - _cumulativeDistances[lo]) / segLen : 0f;

        return EvaluateByT(Mathf.Lerp(lo / (float)sampleCount, hi / (float)sampleCount, frac));
    }

    public bool IsAtEnd(float distance) => distance >= _totalLength;

    // Catmull-Rom spline: smooth curve that passes through every control point
    private Vector3 EvaluateByT(float t)
    {
        if (_points == null || _points.Length < 2) return transform.position;

        int last = _points.Length - 1;
        float scaled = t * last;
        int seg = Mathf.Clamp((int)scaled, 0, last - 1);
        float localT = scaled - seg;

        if (useLinear)
            return Vector3.Lerp(_points[seg].position, _points[Mathf.Min(seg + 1, last)].position, localT);

        Vector3 p0 = _points[Mathf.Max(seg - 1, 0)].position;
        Vector3 p1 = _points[seg].position;
        Vector3 p2 = _points[Mathf.Min(seg + 1, last)].position;
        Vector3 p3 = _points[Mathf.Min(seg + 2, last)].position;

        return CatmullRom(p0, p1, p2, p3, localT);
    }

    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        return 0.5f * (
            2f * p1 +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) +
            (-p0 + 3f * p1 - 3f * p2 + p3) * (t * t * t)
        );
    }

    // Draws the path and waypoints in the Scene view (like Unreal's spline debug draw)
    void OnDrawGizmos()
    {
        if (transform.childCount < 2) return;

        Transform[] pts = new Transform[transform.childCount];
        for (int i = 0; i < pts.Length; i++) pts[i] = transform.GetChild(i);

        int last = pts.Length - 1;
        Gizmos.color = Color.yellow;

        if (useLinear)
        {
            // Draw straight lines between waypoints
            for (int i = 0; i < last; i++)
                Gizmos.DrawLine(pts[i].position, pts[i + 1].position);
        }
        else
        {
            Vector3 prev = pts[0].position;
            for (int i = 1; i <= 100; i++)
            {
                float t = i / 100f;
                float scaled = t * last;
                int seg = Mathf.Clamp((int)scaled, 0, last - 1);
                float localT = scaled - seg;
                Vector3 p0 = pts[Mathf.Max(seg - 1, 0)].position;
                Vector3 p1 = pts[seg].position;
                Vector3 p2 = pts[Mathf.Min(seg + 1, last)].position;
                Vector3 p3 = pts[Mathf.Min(seg + 2, last)].position;
                Vector3 curr = CatmullRom(p0, p1, p2, p3, localT);
                Gizmos.DrawLine(prev, curr);
                prev = curr;
            }
        }

        Gizmos.color = Color.red;
        foreach (var pt in pts) Gizmos.DrawSphere(pt.position, 0.1f);
    }
}
