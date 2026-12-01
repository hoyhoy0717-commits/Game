using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;
using MagicalGirlDefense.Systems;
using UnityEngine;

namespace MagicalGirlDefense.UI
{
    /// <summary>
    /// 프로토타입 HUD (IMGUI). 터치/마우스 모두 동작.
    /// 기준 해상도 가로 1080, 세로 화면 기준. 정식 UI(uGUI)는 M6에서 교체.
    ///
    /// 조작: 대기석/필드 유닛을 탭해서 선택 → 다른 칸을 탭하면 이동(유닛이 있으면 교환).
    ///       선택한 유닛을 다시 탭하면 선택 해제. 선택 중 [판매] 가능.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        const float RefWidth = 1080f;

        GameManager _gm;
        Unit _selected;
        string _toast;
        float _toastUntil;

        GUIStyle _label, _small, _center, _button, _title;

        void Awake() => _gm = GetComponent<GameManager>();

        void Toast(string msg)
        {
            _toast = msg;
            _toastUntil = Time.unscaledTime + 2f;
        }

        void InitStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 30, normal = { textColor = Color.white } };
            _small = new GUIStyle(_label) { fontSize = 24 };
            _center = new GUIStyle(_label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 26, wordWrap = true };
            _title = new GUIStyle(_label) { fontSize = 64, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            if (_gm == null || !_gm.enabled) return;
            InitStyles();

            // 노치/홈바를 피해 안전 영역 안에만 그림
            Rect sa = Screen.safeArea;
            float s = sa.width / RefWidth;
            float h = sa.height / s;
            GUI.matrix = Matrix4x4.TRS(new Vector3(sa.x, Screen.height - sa.yMax, 0f), Quaternion.identity, new Vector3(s, s, 1f));

            DrawTopBar();
            DrawSynergies();
            DrawField(sa, s);
            DrawBottom(h);

            if (_toast != null && Time.unscaledTime < _toastUntil)
                GUI.Label(new Rect(0, h * 0.5f - 40, RefWidth, 80), _toast, _center);

            if (_gm.GameOver) DrawGameOver(h);
        }

        // ---------- 상단 ----------

        void DrawTopBar()
        {
            var w = _gm.Waves;
            GUI.Box(new Rect(0, 0, RefWidth, 130), GUIContent.none);
            string timer = float.IsInfinity(w.WaveTimer) ? "-" : $"{Mathf.Max(0, w.WaveTimer):0}s";
            GUI.Label(new Rect(20, 10, 520, 40), $"웨이브 {w.Wave}/{WaveTable.FinalWave}   다음 {timer}", _label);
            GUI.Label(new Rect(20, 50, 520, 40), $"적 {w.AliveCount}/{WaveTable.EnemyLimit}", _label);
            if (w.Boss != null && w.Boss.Alive)
                GUI.Label(new Rect(20, 88, 700, 40),
                    $"보스 {w.Boss.BossId}  HP {w.Boss.Hp / w.Boss.MaxHp:P0}  남은시간 {w.BossTimer:0}s", _small);

            string xp = _gm.IsMaxLevel ? "MAX" : $"{_gm.Xp}/{_gm.XpToNext}";
            GUI.Label(new Rect(560, 10, 360, 40), $"코인 {_gm.Coins}  (+{_gm.LastIncome})", _label);
            GUI.Label(new Rect(560, 50, 360, 40), $"Lv {_gm.Level}  XP {xp}", _label);
            GUI.Label(new Rect(560, 88, 360, 40), $"필드 {_gm.Board.FieldCount}/{_gm.FieldCapacity}", _small);

            if (GUI.Button(new Rect(940, 20, 120, 90), Time.timeScale > 1f ? "x2" : "x1", _button))
                Time.timeScale = Time.timeScale > 1f ? 1f : 2f;
        }

        void DrawSynergies()
        {
            var list = _gm.Synergy.Visible;
            float y = 140;
            int col = 0;
            foreach (var a in list)
            {
                bool on = a.level >= 0;
                string th = string.Join("/", a.data.thresholds);
                GUI.color = on ? Color.white : new Color(1, 1, 1, 0.45f);
                GUI.Label(new Rect(20 + col * 530, y, 520, 32), $"{a.data.displayName} {a.count} ({th})", _small);
                GUI.color = Color.white;
                col++;
                if (col == 2) { col = 0; y += 30; }
                if (y > 260) break;
            }
        }

        // ---------- 필드 ----------

        void DrawField(Rect sa, float s)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var board = _gm.Board;

            Vector2 a = ToGui(cam, Board.CellToWorld(0, 0), sa, s);
            Vector2 b = ToGui(cam, Board.CellToWorld(1, 0), sa, s);
            float cell = Mathf.Abs(b.x - a.x);

            for (int x = 0; x < Board.Cols; x++)
            for (int y = 0; y < Board.Rows; y++)
            {
                Vector2 c = ToGui(cam, Board.CellToWorld(x, y), sa, s);
                var rect = new Rect(c.x - cell / 2, c.y - cell / 2, cell, cell);
                var u = board.Field[x, y];

                if (u != null)
                {
                    if (u == _selected) GUI.Box(rect, GUIContent.none);
                    GUI.Label(new Rect(rect.x - 20, rect.yMax - 34, rect.width + 40, 30), ShortName(u).Replace("\n", " "), _center);
                }

                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) OnFieldTapped(x, y);
            }
        }

        static Vector2 ToGui(Camera cam, Vector2 world, Rect sa, float s)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            return new Vector2((sp.x - sa.x) / s, (sa.yMax - sp.y) / s);
        }

        void OnFieldTapped(int x, int y)
        {
            if (_gm.GameOver) return;
            var u = _gm.Board.Field[x, y];
            if (_selected != null)
            {
                if (_selected != u && !_gm.Board.MoveToField(_selected, x, y))
                    Toast("필드가 가득 찼어요 (레벨업 필요)");
                _selected = null;
            }
            else if (u != null) _selected = u;
        }

        void OnBenchTapped(int i)
        {
            if (_gm.GameOver) return;
            var u = _gm.Board.Bench[i];
            if (_selected != null)
            {
                if (_selected != u) _gm.Board.MoveToBench(_selected, i);
                _selected = null;
            }
            else if (u != null) _selected = u;
        }

        // ---------- 하단: 선택 정보 / 대기석 / 상점 ----------

        void DrawBottom(float h)
        {
            float top = h - 520;
            GUI.Box(new Rect(0, top, RefWidth, 520), GUIContent.none);

            // 선택 정보 + 판매
            if (_selected != null)
            {
                var d = _selected.Data;
                GUI.Label(new Rect(20, top + 8, 820, 34),
                    $"{d.displayName} {Stars(_selected.Star)} [{d.tier}] {string.Join("+", d.lineages)}  공격 {_selected.CurrentAttack(_gm):0}", _small);
                GUI.Label(new Rect(20, top + 40, 820, 34), d.description, _small);
                if (GUI.Button(new Rect(860, top + 10, 200, 64), $"판매 +{d.SellValue(_selected.Star)}", _button))
                {
                    _gm.Sell(_selected);
                    _selected = null;
                }
            }
            else
            {
                GUI.Label(new Rect(20, top + 20, 1040, 40), "유닛을 탭해서 선택 → 칸을 탭해서 이동", _small);
            }

            // 대기석
            float benchY = top + 90;
            var bench = _gm.Board.Bench;
            float bw = (RefWidth - 40) / bench.Length;
            for (int i = 0; i < bench.Length; i++)
            {
                var r = new Rect(20 + i * bw, benchY, bw - 6, 120);
                var u = bench[i];
                string text = u != null ? ShortName(u) : "";
                GUI.backgroundColor = u == null ? Color.gray : (u == _selected ? Color.yellow : LineageColors.Of(u.Data));
                if (GUI.Button(r, text, _button)) OnBenchTapped(i);
            }
            GUI.backgroundColor = Color.white;

            // 상점
            float shopY = benchY + 140;
            var offers = _gm.Shop.Offers;
            float sw = (RefWidth - 260) / offers.Length;
            for (int i = 0; i < offers.Length; i++)
            {
                var r = new Rect(20 + i * sw, shopY, sw - 8, 200);
                var d = offers[i];
                if (d == null)
                {
                    GUI.Box(r, "-", _center);
                    continue;
                }
                GUI.backgroundColor = LineageColors.OfTier(d.tier);
                string text = $"{d.displayName}\n{string.Join("+", d.lineages)}\n{d.Cost}코인";
                if (GUI.Button(r, text, _button) && !_gm.GameOver)
                {
                    if (!_gm.Shop.Buy(i)) Toast(_gm.Coins < d.Cost ? "코인이 부족해요" : "대기석이 가득 찼어요");
                }
            }
            GUI.backgroundColor = Color.white;

            var cfg = _gm.Db.shop;
            if (GUI.Button(new Rect(RefWidth - 230, shopY, 210, 95), $"새로고침\n{cfg.rerollCost}코인", _button) && !_gm.GameOver)
                if (!_gm.Shop.Reroll()) Toast("코인이 부족해요");
            if (GUI.Button(new Rect(RefWidth - 230, shopY + 105, 210, 95), $"XP +{cfg.buyXpAmount}\n{cfg.buyXpCost}코인", _button) && !_gm.GameOver)
                if (!_gm.Shop.BuyXp()) Toast(_gm.IsMaxLevel ? "최대 레벨" : "코인이 부족해요");
        }

        void DrawGameOver(float h)
        {
            GUI.Box(new Rect(0, 0, RefWidth, h), GUIContent.none);
            GUI.Box(new Rect(0, 0, RefWidth, h), GUIContent.none);
            GUI.Label(new Rect(0, h * 0.35f, RefWidth, 100), _gm.Won ? "승리!" : "패배", _title);
            GUI.Label(new Rect(0, h * 0.35f + 110, RefWidth, 50), _gm.ResultText, _center);
            GUI.Label(new Rect(0, h * 0.35f + 160, RefWidth, 50), $"도달 웨이브 {_gm.Waves.Wave}", _center);
            if (GUI.Button(new Rect(RefWidth / 2 - 180, h * 0.35f + 240, 360, 110), "다시 시작", _button))
                Bootstrap.Restart(_gm);
        }

        static string ShortName(Unit u)
        {
            string n = u.Data.displayName;
            int sp = n.LastIndexOf(' ');
            return (sp >= 0 ? n.Substring(sp + 1) : n) + "\n" + Stars(u.Star);
        }

        static string Stars(int star) => new string('★', star);
    }
}
