using UnityEngine;

namespace MagicalGirlDefense.Systems
{
    /// <summary>닫힌 다각형 경로. 이동 거리(distance)로 위치를 구함.</summary>
    public class PathLoop
    {
        readonly Vector2[] _points;
        readonly float[] _cumulative;
        public float Length { get; }
        public Vector2[] Points => _points;

        public PathLoop(params Vector2[] points)
        {
            _points = points;
            int n = points.Length;
            _cumulative = new float[n + 1];
            for (int i = 0; i < n; i++)
                _cumulative[i + 1] = _cumulative[i] + Vector2.Distance(points[i], points[(i + 1) % n]);
            Length = _cumulative[n];
        }

        public Vector2 Evaluate(float distance)
        {
            float d = distance % Length;
            if (d < 0) d += Length;
            int n = _points.Length;
            for (int i = 0; i < n; i++)
            {
                if (d <= _cumulative[i + 1])
                {
                    float seg = _cumulative[i + 1] - _cumulative[i];
                    float t = seg > 0f ? (d - _cumulative[i]) / seg : 0f;
                    return Vector2.Lerp(_points[i], _points[(i + 1) % n], t);
                }
            }
            return _points[0];
        }
    }
}
