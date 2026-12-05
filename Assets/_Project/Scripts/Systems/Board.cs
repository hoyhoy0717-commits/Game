using System.Collections.Generic;
using System.Linq;
using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;
using UnityEngine;

namespace MagicalGirlDefense.Systems
{
    /// <summary>
    /// 9×9 맵 = 3×3 배치 구역 4곳 + 그 사이의 길 (田 모양).
    ///   x,y = 0,4,8 줄은 적이 다니는 길, 나머지 36칸이 배치 칸.
    ///   대기석 + 자동 합성도 여기서 관리.
    /// </summary>
    public class Board
    {
        public const int Size = 9;
        public const int Cols = Size, Rows = Size;
        public const float CellSize = 1.0f;
        public static readonly Vector2 FieldCenter = Vector2.zero;

        /// <summary>맵 중심에서 바깥 길 중심까지 거리 (4칸).</summary>
        public static float PathHalfWidth => (Size - 1) / 2f * CellSize;
        public static float PathHalfHeight => PathHalfWidth;

        /// <summary>배치 가능한 칸인가 (길이 아닌 칸).</summary>
        public static bool Placeable(int x, int y) =>
            x >= 0 && x < Size && y >= 0 && y < Size && x % 4 != 0 && y % 4 != 0;

        /// <summary>0~3: 왼쪽 위, 오른쪽 위, 왼쪽 아래, 오른쪽 아래 구역.</summary>
        public static int ZoneOf(int x, int y) => (x > 4 ? 1 : 0) + (y < 4 ? 2 : 0);

        readonly GameManager _gm;
        public readonly Unit[] Bench;
        public readonly Unit[,] Field = new Unit[Cols, Rows];

        public Board(GameManager gm, int benchSlots)
        {
            _gm = gm;
            Bench = new Unit[benchSlots];
        }

        public static Vector2 CellToWorld(int x, int y) =>
            FieldCenter + new Vector2((x - (Cols - 1) / 2f) * CellSize, (y - (Rows - 1) / 2f) * CellSize);

        /// <summary>월드 좌표 → 칸. 격자 밖이면 false.</summary>
        public static bool WorldToCell(Vector2 world, out int x, out int y)
        {
            Vector2 local = (world - FieldCenter) / CellSize;
            x = Mathf.FloorToInt(local.x + Cols / 2f);
            y = Mathf.FloorToInt(local.y + Rows / 2f);
            return Placeable(x, y);
        }

        public IEnumerable<Unit> FieldUnits
        {
            get
            {
                for (int x = 0; x < Cols; x++)
                for (int y = 0; y < Rows; y++)
                    if (Field[x, y] != null) yield return Field[x, y];
            }
        }

        public IEnumerable<Unit> AllUnits => FieldUnits.Concat(Bench.Where(b => b != null));
        public int FieldCount => FieldUnits.Count();
        int FreeBenchIndex() => System.Array.IndexOf(Bench, null);

        /// <summary>구매 가능 여부: 대기석 빈칸이 있거나, 사자마자 합성되면 가능.</summary>
        public bool CanAdd(CharacterData d) =>
            FreeBenchIndex() >= 0 || AllUnits.Count(u => u.Data == d && u.Star == 1) >= 2;

        /// <summary>합성 없이 지정 성급으로 대기석에 바로 추가 (제작자 모드).</summary>
        public bool AddDirect(CharacterData d, int star)
        {
            int i = FreeBenchIndex();
            if (i < 0) return false;
            var u = _gm.CreateUnit(d);
            u.SetStar(star);
            Attach(u, Location.AtBench(i));
            _gm.OnBoardChanged();
            return true;
        }

        public bool AddNew(CharacterData d)
        {
            if (!CanAdd(d)) return false;
            var same = AllUnits.Where(u => u.Data == d && u.Star == 1).ToList();
            if (same.Count >= 2)
            {
                // 새로 산 1명 + 기존 2명 → 즉시 합성 (필드에 있는 쪽 유지)
                var keep = same.FirstOrDefault(u => u.OnField) ?? same[0];
                var other = same.First(u => u != keep);
                Remove(other);
                keep.SetStar(2);
                MergeUp(keep);
            }
            else
            {
                var u = _gm.CreateUnit(d);
                Attach(u, Location.AtBench(FreeBenchIndex()));
            }
            _gm.OnBoardChanged();
            return true;
        }

        void MergeUp(Unit keep)
        {
            while (keep.Star < CharacterData.MaxStar)
            {
                var others = AllUnits.Where(u => u != keep && u.Data == keep.Data && u.Star == keep.Star).Take(2).ToList();
                if (others.Count < 2) return;
                foreach (var o in others) Remove(o);
                keep.SetStar(keep.Star + 1);
            }
        }

        public void Remove(Unit u)
        {
            Detach(u);
            Object.Destroy(u.gameObject);
        }

        /// <summary>필드 칸으로 이동. 칸에 다른 유닛이 있으면 자리 교환.</summary>
        public bool MoveToField(Unit u, int x, int y)
        {
            if (!Placeable(x, y)) return false;
            var other = Field[x, y];
            if (other == u) return true;
            if (!u.OnField && other == null && FieldCount >= _gm.FieldCapacity) return false;
            Swap(u, other, Location.AtField(x, y));
            return true;
        }

        public bool MoveToBench(Unit u, int index)
        {
            var other = Bench[index];
            if (other == u) return true;
            Swap(u, other, Location.AtBench(index));
            return true;
        }

        void Swap(Unit u, Unit other, Location target)
        {
            var from = Detach(u);
            if (other != null)
            {
                Detach(other);
                Attach(other, from);
            }
            Attach(u, target);
            _gm.OnBoardChanged();
        }

        // ---------- 위치 관리 ----------

        public struct Location
        {
            public bool field;
            public int x, y, bench;
            public static Location AtField(int x, int y) => new Location { field = true, x = x, y = y, bench = -1 };
            public static Location AtBench(int i) => new Location { field = false, bench = i };
        }

        Location Detach(Unit u)
        {
            Location loc;
            if (u.OnField)
            {
                loc = Location.AtField(u.Cell.x, u.Cell.y);
                if (Field[u.Cell.x, u.Cell.y] == u) Field[u.Cell.x, u.Cell.y] = null;
            }
            else
            {
                loc = Location.AtBench(u.BenchIndex);
                if (u.BenchIndex >= 0 && Bench[u.BenchIndex] == u) Bench[u.BenchIndex] = null;
            }
            u.OnField = false;
            u.BenchIndex = -1;
            return loc;
        }

        void Attach(Unit u, Location loc)
        {
            if (loc.field)
            {
                Field[loc.x, loc.y] = u;
                u.OnField = true;
                u.Cell = new Vector2Int(loc.x, loc.y);
                u.BenchIndex = -1;
                u.transform.position = CellToWorld(loc.x, loc.y);
                u.gameObject.SetActive(true);
            }
            else
            {
                Bench[loc.bench] = u;
                u.OnField = false;
                u.BenchIndex = loc.bench;
                u.gameObject.SetActive(false); // 대기석은 UI로만 표시
            }
        }
    }
}
