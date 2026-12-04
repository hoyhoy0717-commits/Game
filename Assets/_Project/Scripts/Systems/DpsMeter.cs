using UnityEngine;

namespace MagicalGirlDefense.Systems
{
    /// <summary>최근 5초 피해량으로 DPS 계산 (0.5초 버킷 10개).</summary>
    public class DpsMeter
    {
        const int Buckets = 10;
        const float BucketSize = 0.5f;

        readonly float[] _sum = new float[Buckets];
        readonly int[] _stamp = new int[Buckets];

        public double Total { get; private set; }

        public void Add(float damage)
        {
            int tick = Mathf.FloorToInt(Time.time / BucketSize);
            int i = tick % Buckets;
            if (_stamp[i] != tick) { _stamp[i] = tick; _sum[i] = 0f; }
            _sum[i] += damage;
            Total += damage;
        }

        public float Dps
        {
            get
            {
                int now = Mathf.FloorToInt(Time.time / BucketSize);
                float total = 0f;
                for (int i = 0; i < Buckets; i++)
                    if (now - _stamp[i] < Buckets) total += _sum[i];
                return total / (Buckets * BucketSize);
            }
        }
    }
}
