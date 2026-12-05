using System.Linq;
using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;
using MagicalGirlDefense.Systems;
using UnityEngine;

namespace MagicalGirlDefense.UI
{
    /// <summary>
    /// 가로 화면 HUD (IMGUI). 기준 해상도 1920×1080, 안전 영역 안에서 비율 유지 확대/축소.
    ///
    ///  ┌───────────── 상단 바 ─────────────┐
    ///  │시너지│대기석│   필드   │ 유닛 정보 │
    ///  │XP·리롤│      상점        │  옵션   │
    ///
    /// 조작: 유닛 드래그 → 필드/대기석 칸 (교환) / 상점 위에 놓으면 판매. 탭 = 정보 보기.
    /// 단축키(PC): F 경험치, D 리롤, Space 일시정지.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        const float RefW = 1920f, RefH = 1080f;

        // 레이아웃 (기준 좌표)
        static readonly Rect TopBar = new Rect(16, 12, 1888, 68);
        static readonly Rect SynergyRect = new Rect(16, 92, 330, 628);
        static readonly Rect BenchRect = new Rect(358, 92, 180, 628);
        static readonly Rect FieldRect = new Rect(550, 92, 700, 628);
        static readonly Rect InfoRect = new Rect(1262, 92, 642, 628);
        static readonly Rect XpRect = new Rect(16, 732, 330, 336);
        static readonly Rect ShopRect = new Rect(358, 732, 1260, 336);
        static readonly Rect OptionRect = new Rect(1630, 732, 274, 336);

        enum Popup { None, Settings, Codex, ConfirmRestart, DevPin, Dev }

        GameManager _gm;
        float _s, _ox, _oy;   // 스케일, 화면 픽셀 오프셋(왼쪽 위 기준)

        Unit _selected;
        Popup _popup;
        Rect _modalRect;
        string _toast;
        float _toastUntil;

        // 드래그
        Unit _pressUnit;
        Vector2 _pressPos;
        bool _dragging;
        bool _scrolling;
        int _scrollTarget;    // 1 시너지, 2 도감
        float _synScroll, _synContentH;
        float _codexScroll, _codexContentH;

        SpriteRenderer _rangeFill, _rangeRing;

        void Awake()
        {
            _gm = GetComponent<GameManager>();
            Theme.Font = _gm.Db.font;

            // 선택한 유닛의 사거리 표시 (필드 위 반투명 원 + 테두리)
            _rangeFill = MakeWorldSprite("RangeFill", SpriteFactory.Circle, 3);
            _rangeRing = MakeWorldSprite("RangeRing", SpriteFactory.Ring, 4);
        }

        SpriteRenderer MakeWorldSprite(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        void UpdateRangeIndicator()
        {
            var u = _selected;
            bool show = u != null && u.OnField && u.Data.attack > 0f && u.Range > 0f && !_gm.GameOver;
            _rangeFill.enabled = _rangeRing.enabled = show;
            if (!show) return;
            Color c = u.Skill.color != Lineage.None ? LineageColors.Of(u.Skill.color) : LineageColors.Of(u.Data);
            Vector3 pos = u.transform.position;
            float d = u.Range * 2f;
            _rangeFill.transform.position = pos;
            _rangeFill.transform.localScale = Vector3.one * d;
            _rangeFill.color = new Color(c.r, c.g, c.b, 0.16f);
            _rangeRing.transform.position = pos;
            _rangeRing.transform.localScale = Vector3.one * d * (32f / 27f);   // Ring 그림의 고리는 반지름 27/32 위치
            _rangeRing.color = new Color(c.r, c.g, c.b, 0.85f);
        }

        void Toast(string msg)
        {
            _toast = msg;
            _toastUntil = Time.unscaledTime + 2f;
        }

        // ---------- 레이아웃 ----------

        int _noticeSeen;

        void Update()
        {
            if (_gm == null || !_gm.enabled) return;
            if (_gm.NoticeId != _noticeSeen) { _noticeSeen = _gm.NoticeId; Toast(_gm.Notice); }
            if (_selected == null) _selected = null;   // 판매·합성으로 파괴된 유닛 (Unity 가짜 null 정리)
            UpdateRangeIndicator();
            Rect sa = Screen.safeArea;
            _s = Mathf.Min(sa.width / RefW, sa.height / RefH);
            _ox = sa.x + (sa.width - RefW * _s) / 2f;
            _oy = (Screen.height - sa.yMax) + (sa.height - RefH * _s) / 2f;

            // 필드 영역(패널 안쪽)에 월드 카메라를 맞춤
            Rect inner = Shrink(FieldRect, 6);
            _gm.FitFieldTo(new Rect(_ox + inner.x * _s, Screen.height - (_oy + inner.yMax * _s), inner.width * _s, inner.height * _s));
        }

        Vector2 WorldToGui(Vector2 world)
        {
            var cam = Camera.main;
            Vector3 sp = cam.WorldToScreenPoint(world);
            return new Vector2((sp.x - _ox) / _s, (Screen.height - sp.y - _oy) / _s);
        }

        Vector2 GuiToWorld(Vector2 gui)
        {
            var cam = Camera.main;
            var sp = new Vector3(_ox + gui.x * _s, Screen.height - (_oy + gui.y * _s), 10f);
            return cam.ScreenToWorldPoint(sp);
        }

        static Rect Shrink(Rect r, float m) => new Rect(r.x + m, r.y + m, r.width - m * 2, r.height - m * 2);

        Rect BenchSlot(int i)
        {
            const float size = 74f, gap = 10f;
            float x0 = BenchRect.x + (BenchRect.width - (size * 2 + gap)) / 2f;
            return new Rect(x0 + (i % 2) * (size + gap), BenchRect.y + 48 + (i / 2) * (size + gap), size, size);
        }

        Rect CellRectGui(int x, int y)
        {
            Vector2 c = WorldToGui(Board.CellToWorld(x, y));
            Vector2 c2 = WorldToGui(Board.CellToWorld(x, y) + Vector2.right * Board.CellSize);
            float size = Mathf.Abs(c2.x - c.x);
            return new Rect(c.x - size / 2, c.y - size / 2, size, size);
        }

        // ---------- OnGUI ----------

        void OnGUI()
        {
            if (_gm == null || !_gm.enabled || Camera.main == null || _s <= 0f) return;
            GUI.matrix = Matrix4x4.TRS(new Vector3(_ox, _oy, 0f), Quaternion.identity, new Vector3(_s, _s, 1f));
            GUI.depth = 0;

            bool modal = _popup != Popup.None || _gm.GameOver;
            if (!modal) HandlePointer();
            HandleKeys();

            GUI.enabled = !modal;
            DrawTopBar();
            DrawSynergies();
            DrawBench();
            DrawField();
            DrawInfo();
            DrawXpReroll();
            DrawShop();
            DrawOptions();
            GUI.enabled = true;

            DrawDragGhost();

            if (_toast != null && Time.unscaledTime < _toastUntil)
            {
                var r = new Rect(RefW / 2 - 300, 480, 600, 70);
                Theme.Round(r, new Color(0.3f, 0.2f, 0.3f, 0.85f), 35);
                Theme.Label(r, _toast, 26, Color.white, TextAnchor.MiddleCenter, true);
            }

            if (_gm.GameOver) DrawGameOver();
            else if (_popup != Popup.None) DrawPopup();
        }

        // ---------- 입력 ----------

        void HandleKeys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || _gm.GameOver) return;
            switch (e.keyCode)
            {
                case KeyCode.F: TryBuyXp(); e.Use(); break;
                case KeyCode.D: TryReroll(); e.Use(); break;
                case KeyCode.Space: _gm.TogglePause(); e.Use(); break;
                case KeyCode.Escape: _popup = Popup.None; e.Use(); break;
            }
        }

        void HandlePointer()
        {
            var e = Event.current;
            Vector2 m = e.mousePosition;

            switch (e.type)
            {
                case EventType.MouseDown:
                {
                    var u = UnitAt(m);
                    if (u != null)
                    {
                        _pressUnit = u;
                        _pressPos = m;
                        _dragging = false;
                        e.Use();
                    }
                    else if (SynergyRect.Contains(m))
                    {
                        _scrolling = true;
                        _scrollTarget = 1;
                    }
                    break;
                }
                case EventType.MouseDrag:
                    if (_pressUnit != null)
                    {
                        if (!_dragging && (m - _pressPos).sqrMagnitude > 14f * 14f) _dragging = true;
                        e.Use();
                    }
                    else if (_scrolling)
                    {
                        Scroll(-e.delta.y);
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (_pressUnit != null)
                    {
                        if (_dragging) Drop(_pressUnit, m);
                        else _selected = _selected == _pressUnit ? null : _pressUnit;
                        _pressUnit = null;
                        _dragging = false;
                        e.Use();
                    }
                    _scrolling = false;
                    break;
                case EventType.ScrollWheel:
                    if (SynergyRect.Contains(m)) { _scrollTarget = 1; Scroll(-e.delta.y * 20f); e.Use(); }
                    break;
            }
        }

        void Scroll(float dy)
        {
            if (_scrollTarget == 1) _synScroll = Mathf.Clamp(_synScroll - dy, 0f, Mathf.Max(0f, _synContentH - (SynergyRect.height - 60)));
            else if (_scrollTarget == 2) _codexScroll = Mathf.Clamp(_codexScroll - dy, 0f, Mathf.Max(0f, _codexContentH - 560));
        }

        Unit UnitAt(Vector2 gui)
        {
            var bench = _gm.Board.Bench;
            for (int i = 0; i < bench.Length; i++)
                if (bench[i] != null && BenchSlot(i).Contains(gui)) return bench[i];

            if (FieldRect.Contains(gui) && Board.WorldToCell(GuiToWorld(gui), out int x, out int y))
                return _gm.Board.Field[x, y];
            return null;
        }

        void Drop(Unit u, Vector2 gui)
        {
            var bench = _gm.Board.Bench;
            for (int i = 0; i < bench.Length; i++)
                if (BenchSlot(i).Contains(gui)) { _gm.Board.MoveToBench(u, i); return; }

            if (FieldRect.Contains(gui) && Board.WorldToCell(GuiToWorld(gui), out int x, out int y))
            {
                if (!_gm.Board.MoveToField(u, x, y)) Toast($"필드가 가득 찼어요 ({_gm.FieldCapacity}명) — 레벨업 필요");
                return;
            }

            if (ShopRect.Contains(gui))
            {
                int value = u.Data.SellValue(u.Star);
                if (_selected == u) _selected = null;
                _gm.Sell(u);
                Toast($"판매 +{value}G");
            }
        }

        void TryBuyXp()
        {
            if (!_gm.Shop.BuyXp()) Toast(_gm.IsMaxLevel ? "최대 레벨이에요" : "골드가 부족해요");
        }

        void TryReroll()
        {
            if (!_gm.Shop.Reroll()) Toast("골드가 부족해요");
        }

        // ---------- 상단 바 ----------

        void DrawTopBar()
        {
            var w = _gm.Waves;

            // 라운드 + 페이즈
            var r1 = new Rect(16, 12, 300, 68);
            Theme.PanelBox(r1);
            Theme.Label(new Rect(r1.x + 18, r1.y, 70, r1.height), "라운드", 18, Theme.SubText);
            Theme.Label(new Rect(r1.x + 82, r1.y, 70, r1.height), w.Wave.ToString(), 32, Theme.Text, TextAnchor.MiddleLeft, true);
            bool prep = w.Phase == Phase.Prep;
            var badge = new Rect(r1.x + 150, r1.y + 17, 64, 34);
            Theme.Round(badge, prep ? Theme.Prep : Theme.Battle, 17);
            Theme.Label(badge, prep ? "준비" : "전투", 18, Color.white, TextAnchor.MiddleCenter, true);
            string t = float.IsInfinity(w.PhaseTimer) ? "∞" : $"{Mathf.Max(0, w.PhaseTimer):0.0}s";
            Theme.Label(new Rect(r1.x + 222, r1.y, 80, r1.height), t, 24, Theme.Text, TextAnchor.MiddleLeft, true);
            if (prep && GUI.Button(badge, GUIContent.none, GUIStyle.none)) w.SkipPrep();

            // 골드 / 배치 / DPS / 처치
            var r2 = new Rect(324, 12, 430, 68);
            Theme.PanelBox(r2);
            float x = r2.x + 16;
            x = Stat(x, r2, "골드", _gm.Coins.ToString(), Theme.Coin);
            // 처치 코인 진행 (작은 막대: 다 차면 +1)
            Theme.Bar(new Rect(x - 60, r2.yMax - 14, 50, 6), _gm.KillCoinProgress, Theme.Coin, new Color(0.93f, 0.9f, 0.93f));
            x = Stat(x, r2, "배치", $"{_gm.Board.FieldCount}/{_gm.FieldCapacity}", Theme.Text);
            x = Stat(x, r2, "DPS", Theme.Num(_gm.Dps.Dps), Theme.Text);
            Stat(x, r2, "처치", w.Kills.ToString(), Theme.Text);

            // 필드 몬스터 게이지
            var r3 = new Rect(762, 12, 340, 68);
            Theme.PanelBox(r3);
            float ratio = (float)w.AliveCount / WaveTable.EnemyLimit;
            Theme.Label(new Rect(r3.x + 16, r3.y, 120, r3.height), "필드 몬스터", 18, Theme.SubText);
            Theme.Label(new Rect(r3.x + 120, r3.y, 100, r3.height), $"{w.AliveCount} / {WaveTable.EnemyLimit}", 22, ratio > 0.8f ? Theme.Accent : Theme.Text, TextAnchor.MiddleLeft, true);
            Theme.Bar(new Rect(r3.x + 226, r3.y + 28, 100, 12), ratio,
                Color.Lerp(new Color(0.45f, 0.85f, 0.55f), Theme.Accent, ratio), new Color(0.92f, 0.88f, 0.92f));

            // 버튼들
            float bx = 1110;
            if (Theme.SoftButton(new Rect(bx, 16, 150, 60), $"배경  {_gm.BackgroundName(_gm.BackgroundIndex)} ▼"))
                _gm.SetBackground(_gm.BackgroundIndex + 1);
            bx += 158;
            if (GameManager.DevMode)
            {
                if (Theme.Button(new Rect(bx, 16, 90, 60), "DEV", new Color(0.35f, 0.3f, 0.45f), Color.white, 20)) _popup = Popup.Dev;
            }
            else if (Theme.SoftButton(new Rect(bx, 16, 90, 60), "기록")) Toast("기록은 준비 중이에요");
            bx += 98;
            if (Theme.SoftButton(new Rect(bx, 16, 64, 60), _gm.Paused ? "▶" : "II", 22)) _gm.TogglePause();
            bx += 72;
            if (Theme.SoftButton(new Rect(bx, 16, 64, 60), $"{_gm.Speed}x")) _gm.CycleSpeed();
            bx += 72;
            if (Theme.Button(new Rect(bx, 16, 170, 60), $"준비시간 {(_gm.PrepEnabled ? "ON" : "OFF")}",
                    _gm.PrepEnabled ? Theme.AccentSoft : new Color(1, 1, 1, 0.9f), Theme.Text, 20))
                _gm.PrepEnabled = !_gm.PrepEnabled;
            bx += 178;
            if (Theme.SoftButton(new Rect(bx, 16, 90, 60), "설정")) _popup = Popup.Settings;
            bx += 98;
            if (Theme.Button(new Rect(bx, 16, 110, 60), "재시작", new Color(1f, 0.92f, 0.94f), Theme.Accent, 20))
                _popup = Popup.ConfirmRestart;
        }

        float Stat(float x, Rect bar, string label, string value, Color valueColor)
        {
            Theme.Label(new Rect(x, bar.y, 44, bar.height), label, 17, Theme.SubText);
            Theme.Label(new Rect(x + 44, bar.y, 62, bar.height), value, 22, valueColor, TextAnchor.MiddleLeft, true);
            return x + 104;
        }

        // ---------- 시너지 패널 ----------

        void DrawSynergies()
        {
            var r = SynergyRect;
            Theme.PanelBox(r);
            Theme.Label(new Rect(r.x + 18, r.y + 8, 150, 40), "시너지", 24, Theme.Text, TextAnchor.MiddleLeft, true);
            if (Theme.Button(new Rect(r.xMax - 140, r.y + 12, 124, 34), "★ 조합 찾기", Theme.AccentSoft, Theme.Accent, 17, 17))
            {
                _popup = Popup.Codex;
                _codexScroll = 0f;
            }

            var area = new Rect(r.x + 8, r.y + 56, r.width - 16, r.height - 64);
            var list = _gm.Synergy.Visible;
            if (list.Count == 0)
            {
                Theme.Label(area, "필드에 유닛을 배치하면\n시너지가 표시돼요", 20, Theme.SubText, TextAnchor.MiddleCenter, false, true);
                _synContentH = 0;
                return;
            }

            GUI.BeginGroup(area);
            float y = -_synScroll;
            float w = area.width;
            foreach (var kind in new[] { SynergyKind.Lineage, SynergyKind.Trait, SynergyKind.Link })
            {
                var group = list.Where(a => a.data.kind == kind).ToList();
                if (group.Count == 0) continue;
                string title = KindTitle(kind);
                Theme.Label(new Rect(8, y, w, 28), title, 17, Theme.SubText, TextAnchor.MiddleLeft, true);
                y += 30;
                foreach (var a in group) y += DrawSynergyCard(new Rect(0, y, w, 0), a) + 8;
                y += 4;
            }
            GUI.EndGroup();
            _synContentH = y + _synScroll;
        }

        static Color SynergyColor(SynergyData d) => d.kind switch
        {
            SynergyKind.Lineage => LineageColors.Of(d.lineage),
            SynergyKind.Trait => Theme.TagColor,
            _ => Theme.BondColor
        };

        /// <summary>카드 하나 그리고 높이 반환.</summary>
        float DrawSynergyCard(Rect r, ActiveSynergy a)
        {
            bool on = a.level >= 0;
            Color c = SynergyColor(a.data);
            string desc = TierText(a.data, a.level);
            float descH = Theme.Height(desc, r.width - 28, 16) + 6;
            r.height = 70 + descH;

            Theme.PanelBox(r, on ? Theme.WithAlpha(Color.Lerp(c, Color.white, 0.7f), 0.95f) : new Color(1, 1, 1, 0.55f),
                on ? c : Theme.PanelBorder, 14, on ? 2.5f : 1.5f);

            var icon = new Rect(r.x + 10, r.y + 12, 40, 40);
            DrawSynergyIcon(icon, a.data, on ? c : new Color(0.85f, 0.82f, 0.86f));

            Theme.Label(new Rect(r.x + 58, r.y + 6, r.width - 120, 28), a.data.displayName, 19, on ? Theme.Text : Theme.SubText, TextAnchor.MiddleLeft, true);
            bool link = a.data.kind == SynergyKind.Link;
            string countText = link ? (on ? "발동" : "대기") : $"{a.count} / {a.NextThreshold}";
            Theme.Label(new Rect(r.xMax - 70, r.y + 6, 60, 28), countText, 18, on ? c * 0.8f : Theme.SubText, TextAnchor.MiddleRight, true);
            if (a.data.tag == "Moody" && on)
                Theme.Label(new Rect(r.x + 58, r.y + 38, r.width - 70, 22), $"오늘 기분: {Labels.Mood(_gm.Synergy.Mood)}", 15, c * 0.8f, TextAnchor.MiddleRight, true);

            // 단계 칩
            float cx = r.x + 58;
            for (int i = 0; i < (link ? 0 : a.data.thresholds.Length); i++)
            {
                var chip = new Rect(cx, r.y + 38, 38, 22);
                bool reached = i <= a.level;
                Theme.Round(chip, reached ? c : new Color(0.93f, 0.9f, 0.94f), 11);
                Theme.Label(chip, a.data.thresholds[i].ToString(), 15, reached ? Color.white : Theme.SubText, TextAnchor.MiddleCenter, true);
                cx += 44;
            }

            Theme.Label(new Rect(r.x + 14, r.y + 66, r.width - 28, descH), desc, 16, on ? Theme.Text : Theme.SubText, TextAnchor.UpperLeft, false, true);
            return r.height;
        }

        static void DrawSynergyIcon(Rect r, SynergyData d, Color c)
        {
            if (d.icon != null)
            {
                Theme.Circle(r, Theme.WithAlpha(c, 0.35f));
                Theme.SpriteFit(Shrink(r, 4), d.icon);
                return;
            }
            Theme.Circle(r, c);
            string ch = d.displayName.Length > 0 ? d.displayName.Substring(0, 1) : "?";
            Theme.Label(r, ch, 18, Color.white, TextAnchor.MiddleCenter, true);
        }

        // ---------- 대기석 ----------

        void DrawBench()
        {
            var r = BenchRect;
            Theme.PanelBox(r);
            Theme.Label(new Rect(r.x, r.y + 8, r.width, 32), "대기석", 20, Theme.Text, TextAnchor.MiddleCenter, true);

            var bench = _gm.Board.Bench;
            for (int i = 0; i < bench.Length; i++)
            {
                var slot = BenchSlot(i);
                var u = bench[i];
                bool hover = _dragging && slot.Contains(Event.current.mousePosition);
                Theme.Round(slot, hover ? Theme.AccentSoft : Theme.Slot, 12);
                Theme.Border(slot, hover ? Theme.Accent : Theme.SlotBorder, 2f, 12);
                if (u != null && !(u == _pressUnit && _dragging)) DrawUnitFace(slot, u, u == _selected);
            }

            Theme.Label(new Rect(r.x, r.yMax - 40, r.width, 30), "필드 ↔ 대기석\n드래그로 이동", 14, Theme.SubText, TextAnchor.MiddleCenter, false, true);
        }

        /// <summary>얼굴 아이콘 (카드 일러스트 얼굴 부분, 없으면 계열색 원 + 이름).</summary>
        void DrawUnitFace(Rect r, Unit u, bool selected)
        {
            var d = u.Data;
            Color tier = LineageColors.OfTier(d.tier);
            var inner = Shrink(r, 4);
            if (d.CardArt != null)
            {
                if (d.portrait == null) Theme.Round(inner, Color.Lerp(LineageColors.Of(d), Color.white, 0.6f), 10);
                Theme.SpriteCover(inner, d.CardArt, 0.85f, 1.8f);
            }
            else
            {
                Theme.Round(inner, Color.Lerp(LineageColors.Of(d), Color.white, 0.35f), 10);
                Theme.Label(inner, GivenName(d), 17, Theme.Text, TextAnchor.MiddleCenter, true);
            }
            Theme.Border(r, selected ? Theme.Accent : tier, selected ? 4f : 3f, 12);
            Theme.Label(new Rect(r.x, r.yMax - 22, r.width, 20), Stars(u.Star), 15, new Color(1f, 0.75f, 0.2f), TextAnchor.MiddleCenter, true);
        }

        // ---------- 필드 ----------

        void DrawField()
        {
            var r = FieldRect;
            Theme.Border(r, Theme.PanelBorder, 6f, 20);
            Theme.Border(Shrink(r, 5), new Color(1, 1, 1, 0.8f), 2f, 16);

            // 드래그 중인 칸 강조
            if (_dragging && FieldRect.Contains(Event.current.mousePosition) &&
                Board.WorldToCell(GuiToWorld(Event.current.mousePosition), out int hx, out int hy))
            {
                var cell = CellRectGui(hx, hy);
                Theme.Round(cell, Theme.WithAlpha(Theme.Accent, 0.25f), 8);
                Theme.Border(cell, Theme.Accent, 2f, 8);
            }

            // 유닛 이름·별
            foreach (var u in _gm.Board.FieldUnits)
            {
                if (u == _pressUnit && _dragging) continue;
                var cell = CellRectGui(u.Cell.x, u.Cell.y);
                if (u == _selected) Theme.Border(Shrink(cell, 2), Theme.Accent, 3f, 10);
                Theme.Label(new Rect(cell.x - 10, cell.y - 4, cell.width + 20, 20), Stars(u.Star), 15, new Color(1f, 0.72f, 0.15f), TextAnchor.MiddleCenter, true);
                if (u.Data.FieldSprite == null)
                    Theme.Label(new Rect(cell.x - 10, cell.center.y - 12, cell.width + 20, 24), GivenName(u.Data), 15, Theme.Text, TextAnchor.MiddleCenter, true);
            }

            DrawDamageNumbers();
            DrawBossBanner();
        }

        void DrawDamageNumbers()
        {
            if (Event.current.type != EventType.Repaint) return;
            var shadow = new Color(0.25f, 0.12f, 0.25f, 0.85f);
            foreach (var t in _gm.Fx.Texts)
            {
                Vector2 p = WorldToGui(t.pos);
                if (!FieldRect.Contains(p)) continue;
                float a = 1f - Mathf.Clamp01((t.age - Systems.FxSystem.TextLife * 0.6f) / (Systems.FxSystem.TextLife * 0.4f));
                float pop = 1f + 0.4f * Mathf.Max(0f, 1f - t.age * 8f);
                int size = Mathf.RoundToInt((t.big ? 26 : 19) * pop);
                if (t.coin) size = Mathf.RoundToInt(22 * pop);
                var r = new Rect(p.x - 80, p.y - 20, 160, 40);
                Theme.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t.text, size, Theme.WithAlpha(shadow, shadow.a * a), TextAnchor.MiddleCenter, true);
                Theme.Label(r, t.text, size, Theme.WithAlpha(t.color, a), TextAnchor.MiddleCenter, true);
            }
        }

        void DrawBossBanner()
        {
            var boss = _gm.Waves.Boss;
            if (boss == null || !boss.Alive) return;

            var r = new Rect(FieldRect.x + 14, FieldRect.y + 12, FieldRect.width - 28, 78);
            Theme.PanelBox(r, new Color(0.3f, 0.18f, 0.35f, 0.88f), new Color(0.85f, 0.55f, 0.9f), 14);

            var face = new Rect(r.x + 8, r.y + 8, 62, 62);
            var art = GameDatabase.Find(_gm.Db.enemies, boss.BossId);
            Sprite portrait = art?.portrait != null ? art.portrait : art?.sprite;
            if (portrait != null) Theme.SpriteCover(face, portrait, 0.8f);
            else
            {
                Theme.Round(face, new Color(0.55f, 0.25f, 0.6f), 10);
                string bn = BossInfo.Name(boss.BossId) ?? "?";
                Theme.Label(face, bn.Length > 0 ? bn.Substring(0, 1) : "?", 28, Color.white, TextAnchor.MiddleCenter, true);
            }
            Theme.Border(face, new Color(0.95f, 0.7f, 1f), 2f, 10);

            Theme.Label(new Rect(r.x + 82, r.y + 6, 300, 28), BossInfo.Name(boss.BossId), 20, Color.white, TextAnchor.MiddleLeft, true);
            Theme.Label(new Rect(r.x + 280, r.y + 6, r.width - 290, 28), $"“{BossInfo.Line(boss.BossId)}”", 15, new Color(1f, 0.85f, 0.95f), TextAnchor.MiddleLeft);
            float hp = boss.Hp / boss.MaxHp;
            Theme.Bar(new Rect(r.x + 82, r.y + 42, r.width - 260, 18), hp, new Color(0.95f, 0.35f, 0.55f), new Color(1, 1, 1, 0.2f));
            Theme.Label(new Rect(r.xMax - 172, r.y + 36, 164, 30),
                $"{hp:P0} · 남은 {_gm.Waves.BossTimer:0}s", 17, _gm.Waves.BossTimer < 10 ? new Color(1f, 0.6f, 0.6f) : Color.white, TextAnchor.MiddleRight, true);
        }

        // ---------- 유닛 정보 ----------

        void DrawInfo()
        {
            var r = InfoRect;
            Theme.PanelBox(r);
            if (_selected == null)
            {
                Theme.Label(new Rect(r.x, r.y + r.height / 2 - 80, r.width, 60), "UNIT", 40, Theme.WithAlpha(Theme.SubText, 0.4f), TextAnchor.MiddleCenter, true);
                Theme.Label(new Rect(r.x + 40, r.y + r.height / 2, r.width - 80, 60),
                    "필드나 대기석의 유닛을 누르면\n여기에 정보가 나와요", 20, Theme.SubText, TextAnchor.MiddleCenter, false, true);
                return;
            }

            var u = _selected;
            var d = u.Data;
            var mods = u.Mods;
            Color tier = LineageColors.OfTier(d.tier);

            // 일러스트
            var card = new Rect(r.x + 20, r.y + 20, 250, 334);
            Theme.Round(card, Color.Lerp(LineageColors.Of(d), Color.white, 0.55f), 16);
            if (d.CardArt != null) Theme.SpriteCover(Shrink(card, 3), d.CardArt, 0.7f);
            else Theme.Label(card, GivenName(d), 40, Theme.WithAlpha(Theme.Text, 0.5f), TextAnchor.MiddleCenter, true);
            Theme.Border(card, tier, 4f, 16);

            // 이름·등급
            float x = card.xMax + 20, w = r.xMax - x - 20, y = r.y + 20;
            Theme.Label(new Rect(x, y, w, 40), d.displayName, 30, Theme.Text, TextAnchor.MiddleLeft, true);
            y += 40;
            Theme.Label(new Rect(x, y, w, 26), d.magicalName, 18, Theme.SubText);
            y += 32;
            var tierPill = new Rect(x, y, 90, 30);
            Theme.Round(tierPill, tier, 15);
            Theme.Label(tierPill, Labels.Tier(d.tier), 16, Color.white, TextAnchor.MiddleCenter, true);
            Theme.Label(new Rect(x + 100, y, 120, 30), Stars(u.Star), 24, new Color(1f, 0.72f, 0.15f), TextAnchor.MiddleLeft, true);
            Theme.Label(new Rect(x + 200, y, w - 200, 30), u.OnField ? "필드" : "대기석", 16, Theme.SubText, TextAnchor.MiddleRight);
            y += 40;

            // 태그
            float tx = x;
            foreach (var l in d.lineages) tx = Chip(tx, y, Labels.Lineage(l), LineageColors.Of(l));
            foreach (var tg in d.tags) tx = Chip(tx, y, Labels.Tag(tg), Theme.TagColor);
            Chip(tx, y, Labels.Role(d.role), new Color(0.6f, 0.6f, 0.7f));
            y += 44;

            // 능력치
            float atk = u.CurrentAttack(_gm);
            float spd = u.AttackSpeed(_gm);
            var sk = u.Skill;
            float range = u.Range;
            y = StatRow(x, y, w, "공격력", d.attack > 0 ? atk.ToString("0") : "-");
            y = StatRow(x, y, w, "공격 속도", d.attackSpeed > 0 ? spd.ToString("0.00") : "-");
            y = StatRow(x, y, w, "사거리", range > 0 ? range.ToString("0.0") : "-");
            y = StatRow(x, y, w, "DPS", d.attack > 0 ? Theme.Num(atk * spd) : "-");
            y = StatRow(x, y, w, "누적 피해", Theme.Num(u.TotalDamage));

            // 스킬
            var skill = new Rect(r.x + 20, card.yMax + 16, r.width - 40, 150);
            Theme.Round(skill, new Color(1f, 0.95f, 0.98f), 14);
            bool passive = sk.chance <= 0f || sk.type == SkillType.AttackBuff || sk.type == SkillType.AttackSpeedBuff
                           || sk.type == SkillType.GoldBuff || sk.type == SkillType.Execute;
            string chance = passive ? "상시" : sk.chance >= 1f ? "매 공격" : $"{sk.chance * (1f + mods.skillChancePct):P0}";
            string form = sk.formName != null ? $"{sk.formName} · " : "";
            Theme.Label(new Rect(skill.x + 16, skill.y + 8, skill.width - 32, 30), $"{form}스킬 · {Labels.Skill(sk.type)}  <size=16><color=#9a8aa0>{chance}</color></size>", 20, Theme.Accent, TextAnchor.MiddleLeft, true);
            string desc = sk.formName != null ? sk.description + (u.Form == Lineage.None ? "\n(붙어 있는 아군 계열에 공명해 모습이 바뀜)" : "") : d.description;
            Theme.Label(new Rect(skill.x + 16, skill.y + 42, skill.width - 32, 64), desc, 18, Theme.Text, TextAnchor.UpperLeft, false, true);

            // 이 유닛에 걸린 시너지 효과 + 그린 성장
            var parts = u.OnField ? mods.Summary(_gm.Synergy.Mood).ToList() : new System.Collections.Generic.List<string>();
            if (u.Growth > 0f) parts.Insert(0, $"성장 +{u.Growth:P0}");
            string synText = parts.Count > 0 ? "시너지: " + string.Join(" · ", parts) : (u.OnField ? "걸린 시너지 없음" : "필드에 배치하면 시너지 적용");
            Theme.Label(new Rect(skill.x + 16, skill.yMax - 46, skill.width - 32, 42), synText, 15, Theme.Accent, TextAnchor.UpperLeft, true, true);

            // 타겟 (유닛마다 따로)
            if (d.attack > 0f && Theme.SoftButton(new Rect(r.x + 20, r.yMax - 76, 300, 58), "타겟: " + TargetName(u.TargetMode) + "  ▼", 19))
            {
                u.TargetMode = (TargetMode)(((int)u.TargetMode + 1) % 4);
                _gm.TargetMode = u.TargetMode;   // 다음에 사는 유닛도 같은 설정으로
            }

            // 판매
            int value = d.SellValue(u.Star);
            if (Theme.AccentButton(new Rect(r.xMax - 200, r.yMax - 76, 180, 58), $"판매 +{value}G"))
            {
                _gm.Sell(u);
                _selected = null;
                Toast($"판매 +{value}G");
            }
        }

        float Chip(float x, float y, string text, Color c)
        {
            float w = Theme.Style(16, Theme.Text, TextAnchor.MiddleCenter, true).CalcSize(new GUIContent(text)).x + 28;
            var r = new Rect(x, y, w, 30);
            Theme.Round(r, Theme.WithAlpha(Color.Lerp(c, Color.white, 0.6f), 1f), 15);
            Theme.Circle(new Rect(r.x + 9, r.y + 10, 10, 10), c);
            Theme.Label(new Rect(r.x + 14, r.y, r.width - 14, r.height), text, 16, Theme.Text, TextAnchor.MiddleCenter, true);
            return x + w + 6;
        }

        float StatRow(float x, float y, float w, string label, string value)
        {
            Theme.Label(new Rect(x, y, 140, 30), label, 18, Theme.SubText);
            Theme.Label(new Rect(x + 140, y, w - 140, 30), value, 20, Theme.Text, TextAnchor.MiddleLeft, true);
            return y + 32;
        }

        // ---------- 경험치·리롤 ----------

        void DrawXpReroll()
        {
            var cfg = _gm.Db.shop;
            var xp = new Rect(XpRect.x, XpRect.y, 157, XpRect.height);
            var rr = new Rect(XpRect.x + 173, XpRect.y, 157, XpRect.height);

            // 경험치
            Theme.PanelBox(xp);
            Theme.Label(new Rect(xp.x + 14, xp.y + 14, 110, 28), "경험치 구매", 18, Theme.Text, TextAnchor.MiddleLeft, true);
            KeyHint(new Rect(xp.xMax - 36, xp.y + 16, 24, 24), "F");
            Theme.Label(new Rect(xp.x, xp.y + 90, xp.width, 60), $"Lv.{_gm.Level}" + (_gm.IsMaxLevel ? " MAX" : ""), 32, Theme.Accent, TextAnchor.MiddleCenter, true);
            float t = _gm.IsMaxLevel ? 1f : (float)_gm.Xp / Mathf.Max(1, _gm.XpToNext);
            Theme.Bar(new Rect(xp.x + 18, xp.y + 160, xp.width - 36, 14), t, Theme.Accent, new Color(0.94f, 0.9f, 0.94f));
            Theme.Label(new Rect(xp.x, xp.y + 178, xp.width, 26), _gm.IsMaxLevel ? "MAX" : $"{_gm.Xp} / {_gm.XpToNext}", 16, Theme.SubText, TextAnchor.MiddleCenter);
            Theme.Label(new Rect(xp.x, xp.y + 214, xp.width, 26), $"필드 {_gm.FieldCapacity}명", 16, Theme.SubText, TextAnchor.MiddleCenter);
            if (Theme.Button(new Rect(xp.x + 14, xp.yMax - 74, xp.width - 28, 58), $"{cfg.buyXpCost}G → +{cfg.buyXpAmount}XP",
                    _gm.IsMaxLevel ? new Color(0.92f, 0.9f, 0.92f) : Theme.AccentSoft, Theme.Text, 17))
                TryBuyXp();

            // 리롤
            Theme.PanelBox(rr);
            Theme.Label(new Rect(rr.x + 14, rr.y + 14, 100, 28), "리롤", 18, Theme.Text, TextAnchor.MiddleLeft, true);
            KeyHint(new Rect(rr.xMax - 36, rr.y + 16, 24, 24), "D");
            var dice = new Rect(rr.center.x - 40, rr.y + 92, 80, 80);
            var rerollIcon = _gm.Db.UiIcon("reroll");
            if (rerollIcon != null) Theme.SpriteFit(dice, rerollIcon);
            else DrawDice(dice);
            Theme.Label(new Rect(rr.x, rr.y + 190, rr.width, 26), _gm.Shop.Locked ? "상점 고정 중" : "새 카드 5장", 16, Theme.SubText, TextAnchor.MiddleCenter);
            if (Theme.Button(new Rect(rr.x + 14, rr.yMax - 74, rr.width - 28, 58), _gm.Shop.FreeRerolls > 0 ? $"무료 ×{_gm.Shop.FreeRerolls}" : $"{cfg.rerollCost}G", Theme.AccentSoft, Theme.Text, 20))
                TryReroll();
        }

        static void KeyHint(Rect r, string key)
        {
            Theme.Round(r, new Color(0.95f, 0.9f, 0.94f), 6);
            Theme.Border(r, Theme.SlotBorder, 1.5f, 6);
            Theme.Label(r, key, 14, Theme.SubText, TextAnchor.MiddleCenter, true);
        }

        static void DrawDice(Rect r)
        {
            Theme.Round(r, Color.white, 16);
            Theme.Border(r, Theme.Accent, 3f, 16);
            float d = r.width / 4f, s = r.width * 0.16f;
            foreach (var p in new[] { new Vector2(1, 1), new Vector2(3, 1), new Vector2(2, 2), new Vector2(1, 3), new Vector2(3, 3) })
                Theme.Circle(new Rect(r.x + p.x * d - s / 2, r.y + p.y * d - s / 2, s, s), Theme.Accent);
        }

        // ---------- 상점 (휴대폰 프레임) ----------

        void DrawShop()
        {
            var phone = ShopRect;
            bool sellHover = _dragging && phone.Contains(Event.current.mousePosition);
            Theme.Round(phone, new Color(0.93f, 0.78f, 0.86f), 44);
            Theme.Border(phone, new Color(0.62f, 0.45f, 0.58f), 3f, 44);
            var screen = Shrink(phone, 16);
            Theme.Round(screen, sellHover ? new Color(1f, 0.88f, 0.92f) : new Color(1f, 0.97f, 0.985f), 30);

            // 카메라 홀 / 홈 바
            Theme.Circle(new Rect(phone.x + 6, phone.center.y - 5, 10, 10), new Color(0.35f, 0.25f, 0.35f));
            Theme.Round(new Rect(phone.center.x - 60, screen.yMax - 12, 120, 5), new Color(0.6f, 0.5f, 0.6f, 0.6f), 3);

            // 상태 바
            float sy = screen.y + 6;
            Theme.Label(new Rect(screen.x + 30, sy, 300, 30), "<color=#f06aa0>★</color> Magical Shop", 18, Theme.Text, TextAnchor.MiddleLeft, true);
            Theme.Label(new Rect(screen.center.x - 60, sy, 120, 30), System.DateTime.Now.ToString("HH:mm"), 18, Theme.Text, TextAnchor.MiddleCenter, true);
            CoinLabel(new Rect(screen.xMax - 180, sy, 100, 30), _gm.Coins.ToString(), 18);
            var battery = new Rect(screen.xMax - 70, sy + 9, 38, 14);
            Theme.Border(battery, Theme.Text, 1.5f, 3);
            Theme.Round(new Rect(battery.x + 3, battery.y + 3, 28, 8), new Color(0.45f, 0.8f, 0.5f), 2);

            if (sellHover && _pressUnit != null)
            {
                Theme.Label(new Rect(screen.x, screen.y + 40, screen.width, screen.height - 60),
                    $"여기에 놓으면 판매  +{_pressUnit.Data.SellValue(_pressUnit.Star)}G", 30, Theme.Accent, TextAnchor.MiddleCenter, true);
                return;
            }

            // 카드 5장
            var offers = _gm.Shop.Offers;
            float areaX = screen.x + 30, areaW = screen.width - 50, gap = 14f;
            float cw = (areaW - gap * (offers.Length - 1)) / offers.Length;
            float cy = screen.y + 42, ch = screen.height - 64;
            for (int i = 0; i < offers.Length; i++)
            {
                var r = new Rect(areaX + i * (cw + gap), cy, cw, ch);
                var d = offers[i];
                if (d == null)
                {
                    Theme.Round(r, new Color(0.97f, 0.93f, 0.95f), 16);
                    Theme.Border(r, Theme.SlotBorder, 1.5f, 16);
                    Theme.Label(r, "SOLD", 22, Theme.WithAlpha(Theme.SubText, 0.5f), TextAnchor.MiddleCenter, true);
                    continue;
                }
                if (DrawShopCard(r, d))
                {
                    if (!_gm.Shop.Buy(i))
                        Toast(_gm.Coins < d.Cost ? "골드가 부족해요" : "대기석이 가득 찼어요");
                }
            }
        }

        bool DrawShopCard(Rect r, CharacterData d)
        {
            Color tier = LineageColors.OfTier(d.tier);
            int owned = _gm.Board.AllUnits.Count(u => u.Data == d && u.Star == 1);
            bool canAfford = _gm.Coins >= d.Cost;
            bool hover = r.Contains(Event.current.mousePosition) && GUI.enabled;

            Theme.Round(r, hover ? new Color(1f, 0.97f, 0.99f) : Color.white, 16);
            Theme.Round(new Rect(r.x, r.y, r.width, r.height), Theme.WithAlpha(Color.Lerp(tier, Color.white, 0.75f), 0.6f), 16);

            // 일러스트 (왼쪽)
            var art = new Rect(r.x + 6, r.y + 6, r.width * 0.42f, r.height - 12);
            Theme.Round(art, Color.Lerp(LineageColors.Of(d), Color.white, 0.45f), 12);
            if (d.CardArt != null) Theme.SpriteCover(art, d.CardArt, 0.75f);
            else Theme.Label(art, GivenName(d).Substring(0, 1), 44, Theme.WithAlpha(Color.white, 0.9f), TextAnchor.MiddleCenter, true);

            // 비용 뱃지
            var cost = new Rect(r.x + 10, r.y + 10, 40, 30);
            Theme.Round(cost, new Color(0.3f, 0.22f, 0.3f, 0.8f), 15);
            CoinLabel(cost, d.Cost.ToString(), 17, true);

            // 정보 (오른쪽)
            float x = art.xMax + 10, w = r.xMax - x - 8, y = r.y + 10;
            Theme.Label(new Rect(x, y, w, 30), GivenName(d), 22, Theme.Text, TextAnchor.MiddleLeft, true);
            y += 32;
            var role = new Rect(x, y, 60, 24);
            Theme.Round(role, new Color(0.88f, 0.9f, 1f), 12);
            Theme.Label(role, Labels.Role(d.role), 14, new Color(0.35f, 0.4f, 0.7f), TextAnchor.MiddleCenter, true);
            y += 32;

            foreach (var l in d.lineages)
            {
                Theme.Circle(new Rect(x, y + 7, 10, 10), LineageColors.Of(l));
                Theme.Label(new Rect(x + 16, y, w - 16, 24), Labels.Lineage(l), 15, Theme.Text);
                y += 24;
            }
            foreach (var tg in d.tags)
            {
                Theme.Circle(new Rect(x, y + 7, 10, 10), Theme.TagColor);
                Theme.Label(new Rect(x + 16, y, w - 16, 24), Labels.Tag(tg), 15, Theme.Text);
                y += 24;
            }

            // 능력치
            float by = r.yMax - 64;
            StatPill(new Rect(x, by, w, 26), "공", d.attack > 0 ? d.attack.ToString("0") : "-");
            StatPill(new Rect(x, by + 30, w, 26), "속", d.attackSpeed > 0 ? d.attackSpeed.ToString("0.00") : "-");

            // 합성 예고
            if (owned >= 2)
            {
                var m = new Rect(art.x + 4, art.yMax - 30, art.width - 8, 26);
                Theme.Round(m, Theme.Accent, 13);
                Theme.Label(m, "★★ 합성!", 15, Color.white, TextAnchor.MiddleCenter, true);
            }
            else if (owned == 1)
            {
                var m = new Rect(art.x + 4, art.yMax - 30, art.width - 8, 26);
                Theme.Round(m, Theme.WithAlpha(Theme.Text, 0.6f), 13);
                Theme.Label(m, "보유 1", 15, Color.white, TextAnchor.MiddleCenter, true);
            }

            Theme.Border(r, owned >= 2 ? Theme.Accent : tier, owned >= 2 ? 4f : 3f, 16);
            if (!canAfford) Theme.Round(r, new Color(1, 1, 1, 0.45f), 16);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        static void StatPill(Rect r, string label, string value)
        {
            Theme.Round(r, new Color(0.97f, 0.93f, 0.96f), 13);
            Theme.Label(new Rect(r.x + 10, r.y, 30, r.height), label, 14, Theme.SubText, TextAnchor.MiddleLeft, true);
            Theme.Label(new Rect(r.x + 30, r.y, r.width - 40, r.height), value, 15, Theme.Text, TextAnchor.MiddleRight, true);
        }

        void CoinLabel(Rect r, string text, int size, bool light = false)
        {
            var icon = _gm.Db.UiIcon("coin");
            var ir = new Rect(r.x + 6, r.center.y - size * 0.45f, size * 0.9f, size * 0.9f);
            if (icon != null) Theme.SpriteFit(ir, icon);
            else
            {
                Theme.Circle(ir, Theme.Coin);
                Theme.Border(ir, new Color(0.85f, 0.6f, 0.1f), 1.5f, ir.width / 2);
            }
            Theme.Label(new Rect(ir.xMax + 4, r.y, r.width - ir.width - 10, r.height), text, size, light ? Color.white : Theme.Text, TextAnchor.MiddleLeft, true);
        }

        // ---------- 옵션 ----------

        void DrawOptions()
        {
            var r = OptionRect;
            Theme.PanelBox(r);
            float x = r.x + 18, w = r.width - 36, y = r.y + 18;

            bool locked = _gm.Shop.Locked;
            if (Theme.Button(new Rect(x, y, w, 56), locked ? "상점 고정 ON" : "상점 고정 OFF",
                    locked ? Theme.Accent : new Color(1f, 0.97f, 0.9f), locked ? Color.white : Theme.Text, 19))
                _gm.Shop.Locked = !locked;
            y += 68;

            int income = _gm.Db.shop.WaveIncome(_gm.Coins, _gm.WaveEndBonus(), _gm.Synergy.Mods.interestCap);
            Theme.Label(new Rect(x, y, w, 26), "다음 웨이브 수입", 16, Theme.SubText);
            y += 26;
            CoinLabel(new Rect(x, y, w, 32), $"+{income}", 22);
            y += 44;

            if (_gm.Waves.Phase == Phase.Prep)
                if (Theme.AccentButton(new Rect(x, r.yMax - 70, w, 52), "준비 완료 ▶", 20))
                    _gm.Waves.SkipPrep();
        }

        static string TargetName(TargetMode m) => m switch
        {
            TargetMode.Boss => "보스 우선",
            TargetMode.First => "선두 우선",
            TargetMode.LowHp => "체력 낮은 적",
            TargetMode.HighHp => "체력 높은 적",
            _ => m.ToString()
        };

        // ---------- 드래그 고스트 ----------

        void DrawDragGhost()
        {
            if (!_dragging || _pressUnit == null) return;
            var m = Event.current.mousePosition;
            var r = new Rect(m.x - 40, m.y - 40, 80, 80);
            GUI.color = new Color(1, 1, 1, 0.85f);
            DrawUnitFace(r, _pressUnit, true);
            GUI.color = Color.white;
        }

        // ---------- 팝업 ----------

        void DrawPopup()
        {
            Theme.Round(new Rect(0, 0, RefW, RefH), Theme.Dim, 0);

            switch (_popup)
            {
                case Popup.Settings: DrawSettings(); break;
                case Popup.Codex: DrawCodex(); break;
                case Popup.ConfirmRestart: DrawConfirmRestart(); break;
                case Popup.DevPin: DrawDevPin(); break;
                case Popup.Dev: DrawDev(); break;
            }

            // 팝업 바깥을 누르면 닫기
            var e = Event.current;
            if (_popup != Popup.None && e.type == EventType.MouseUp && !_modalRect.Contains(e.mousePosition))
            {
                _popup = Popup.None;
                e.Use();
            }
        }

        Rect Modal(float w, float h, string title)
        {
            var r = new Rect((RefW - w) / 2, (RefH - h) / 2, w, h);
            _modalRect = r;
            Theme.PanelBox(r, new Color(1f, 0.98f, 0.99f), Theme.PanelBorder, 24, 3);
            Theme.Label(new Rect(r.x + 30, r.y + 16, w - 120, 50), title, 28, Theme.Text, TextAnchor.MiddleLeft, true);
            if (Theme.SoftButton(new Rect(r.xMax - 76, r.y + 18, 54, 46), "X", 22)) _popup = Popup.None;
            return r;
        }

        void DrawSettings()
        {
            var r = Modal(620, 600, "설정");
            float x = r.x + 40, w = r.width - 80, y = r.y + 96;

            y = SettingRow(x, y, w, "준비시간", _gm.PrepEnabled ? "ON" : "OFF", () => _gm.PrepEnabled = !_gm.PrepEnabled);
            y = SettingRow(x, y, w, "배경", _gm.BackgroundName(_gm.BackgroundIndex), () => _gm.SetBackground(_gm.BackgroundIndex + 1));
            y = SettingRow(x, y, w, "프레임", Application.targetFrameRate >= 60 ? "60fps" : "30fps",
                () => Application.targetFrameRate = Application.targetFrameRate >= 60 ? 30 : 60);
            y = SettingRow(x, y, w, "배속", $"{_gm.Speed}x", _gm.CycleSpeed);
            y = SettingRow(x, y, w, "공격 이펙트", _gm.Fx.Enabled ? "ON" : "OFF", () => _gm.Fx.Enabled = !_gm.Fx.Enabled);
            y = SettingRow(x, y, w, "피해 숫자", _gm.Fx.ShowDamage ? "ON" : "OFF", () => _gm.Fx.ShowDamage = !_gm.Fx.ShowDamage);
            y = SettingRow(x, y, w, "제작자 모드", GameManager.DevMode ? "열기" : "잠김", () =>
            {
                _pin = "";
                _popup = GameManager.DevMode ? Popup.Dev : Popup.DevPin;
            });

            if (Theme.Button(new Rect(x, r.yMax - 84, w, 56), "처음부터 다시", new Color(1f, 0.92f, 0.94f), Theme.Accent, 22))
                _popup = Popup.ConfirmRestart;
        }

        float SettingRow(float x, float y, float w, string label, string value, System.Action onClick)
        {
            Theme.Label(new Rect(x, y, 200, 54), label, 22, Theme.Text, TextAnchor.MiddleLeft, true);
            if (Theme.SoftButton(new Rect(x + w - 220, y + 4, 220, 46), value, 20)) onClick();
            return y + 64;
        }

        // ---------- 제작자 모드 ----------

        string _pin = "";
        int _devStar = 1;
        int _devWave = 1;

        void DrawDevPin()
        {
            var r = Modal(520, 680, "제작자 모드");
            Theme.Label(new Rect(r.x, r.y + 70, r.width, 30), "비밀번호 4자리", 18, Theme.SubText, TextAnchor.MiddleCenter);

            // 입력 칸 (●)
            for (int i = 0; i < 4; i++)
            {
                var box = new Rect(r.center.x - 150 + i * 78, r.y + 110, 66, 76);
                Theme.Round(box, new Color(0.97f, 0.93f, 0.96f), 14);
                Theme.Border(box, i == _pin.Length ? Theme.Accent : Theme.SlotBorder, 2f, 14);
                if (i < _pin.Length) Theme.Label(box, "●", 30, Theme.Text, TextAnchor.MiddleCenter, true);
            }

            // 키보드 숫자 입력도 받음
            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode >= KeyCode.Alpha0 && e.keyCode <= KeyCode.Alpha9) { PinKey((char)('0' + (e.keyCode - KeyCode.Alpha0))); e.Use(); }
                else if (e.keyCode >= KeyCode.Keypad0 && e.keyCode <= KeyCode.Keypad9) { PinKey((char)('0' + (e.keyCode - KeyCode.Keypad0))); e.Use(); }
                else if (e.keyCode == KeyCode.Backspace) { PinKey('<'); e.Use(); }
            }

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "←", "0", "C" };
            for (int i = 0; i < keys.Length; i++)
            {
                var k = new Rect(r.center.x - 195 + (i % 3) * 134, r.y + 212 + (i / 3) * 104, 122, 92);
                if (Theme.SoftButton(k, keys[i], 30))
                    PinKey(keys[i] == "←" ? '<' : keys[i] == "C" ? 'C' : keys[i][0]);
            }
        }

        void PinKey(char k)
        {
            if (k == 'C') _pin = "";
            else if (k == '<') { if (_pin.Length > 0) _pin = _pin.Substring(0, _pin.Length - 1); }
            else if (_pin.Length < 4) _pin += k;

            if (_pin.Length < 4) return;
            if (_gm.TryUnlockDev(_pin))
            {
                _popup = Popup.Dev;
                _devWave = Mathf.Max(1, _gm.Waves.Wave);
                Toast("제작자 모드 ON");
            }
            else Toast("비밀번호가 틀렸어요");
            _pin = "";
        }

        void DrawDev()
        {
            var r = Modal(1440, 900, "제작자 모드 (테스트)");
            float x = r.x + 30, y = r.y + 86, w = 420, half = (w - 10) / 2;

            // 코인
            if (Theme.SoftButton(new Rect(x, y, half, 56), "코인 +100", 20)) _gm.Coins += 100;
            if (DevToggle(new Rect(x + half + 10, y, half, 56), "코인 무한", GameManager.DevInfiniteCoins))
                GameManager.DevInfiniteCoins = !GameManager.DevInfiniteCoins;
            y += 66;
            // 레벨
            if (Theme.SoftButton(new Rect(x, y, half, 56), $"레벨 +1  (Lv{_gm.Level})", 20)) _gm.DevLevelUp(false);
            if (Theme.SoftButton(new Rect(x + half + 10, y, half, 56), "최대 레벨", 20)) _gm.DevLevelUp(true);
            y += 66;
            // 무적·배속
            if (DevToggle(new Rect(x, y, half, 56), "무적 (패배 X)", GameManager.DevGodMode))
                GameManager.DevGodMode = !GameManager.DevGodMode;
            int[] speeds = { 1, 2, 3, 5, 10 };
            int si = System.Array.IndexOf(speeds, _gm.Speed);
            if (Theme.SoftButton(new Rect(x + half + 10, y, half, 56), $"배속 {_gm.Speed}x ▶", 20))
                _gm.DevSetSpeed(speeds[(si + 1) % speeds.Length]);
            y += 66;
            // 적·웨이브
            if (Theme.SoftButton(new Rect(x, y, half, 56), "적 모두 제거", 20)) { _gm.Waves.DevClearEnemies(); Toast("적을 모두 지웠어요"); }
            if (Theme.SoftButton(new Rect(x + half + 10, y, half, 56), "다음 웨이브 ▶▶", 20)) _gm.Waves.DevEndBattle();
            y += 66;
            // 적 체력 배율 (새로 나오는 적부터 적용)
            float[] muls = { 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 3f, 5f };
            int mi = System.Array.IndexOf(muls, GameManager.DevHpMul);
            if (Theme.SoftButton(new Rect(x, y, 70, 56), "◀", 18)) GameManager.DevHpMul = muls[Mathf.Max(0, (mi < 0 ? 3 : mi) - 1)];
            var mr = new Rect(x + 76, y, w - 152, 56);
            Theme.Round(mr, Color.white, 12);
            Theme.Label(mr, $"적 체력 ×{GameManager.DevHpMul:0.##}", 20, GameManager.DevHpMul == 1f ? Theme.Text : Theme.Accent, TextAnchor.MiddleCenter, true);
            if (Theme.SoftButton(new Rect(x + w - 70, y, 70, 56), "▶", 18)) GameManager.DevHpMul = muls[Mathf.Min(muls.Length - 1, (mi < 0 ? 3 : mi) + 1)];
            y += 80;

            Theme.Label(new Rect(x, y, w, 30), $"웨이브 이동 (지금 {_gm.Waves.Wave})", 18, Theme.SubText, TextAnchor.MiddleLeft, true);
            y += 34;
            float bw = 70;
            if (Theme.SoftButton(new Rect(x, y, bw, 56), "-10", 18)) _devWave -= 10;
            if (Theme.SoftButton(new Rect(x + 76, y, bw, 56), "-1", 18)) _devWave -= 1;
            _devWave = Mathf.Clamp(_devWave, 1, WaveTable.FinalWave);
            var wv = new Rect(x + 152, y, 116, 56);
            Theme.Round(wv, Color.white, 12);
            Theme.Label(wv, _devWave.ToString(), 26, Theme.Text, TextAnchor.MiddleCenter, true);
            if (Theme.SoftButton(new Rect(x + 274, y, bw, 56), "+1", 18)) _devWave += 1;
            if (Theme.SoftButton(new Rect(x + 350, y, bw, 56), "+10", 18)) _devWave += 10;
            _devWave = Mathf.Clamp(_devWave, 1, WaveTable.FinalWave);
            y += 64;
            if (Theme.AccentButton(new Rect(x, y, w, 56), $"{_devWave}웨이브로 이동", 20))
            {
                _gm.Waves.DevJumpTo(_devWave);
                Toast($"{_devWave}웨이브부터 시작");
            }
            y += 76;

            var wt = _gm.Db.waveTable.Get(_devWave);
            Theme.Label(new Rect(x, y, w, 90),
                $"{_devWave}웨이브: {(wt.isBoss ? "보스" : $"적 {wt.enemyCount}마리")}  체력 {Theme.Num(wt.hp)}  방어 {wt.defense:0}\n" +
                $"필드 적 {_gm.Waves.AliveCount} / {WaveTable.EnemyLimit}   총 DPS {Theme.Num(_gm.Dps.Dps)}",
                16, Theme.SubText, TextAnchor.UpperLeft, false, true);

            // 캐릭터 지급
            float gx = r.x + 490, gy = r.y + 86, gw = r.xMax - 30 - gx;
            Theme.Label(new Rect(gx, gy, 260, 50), "캐릭터 지급 (대기석)", 20, Theme.Text, TextAnchor.MiddleLeft, true);
            for (int s = 1; s <= CharacterData.MaxStar; s++)
            {
                var sb = new Rect(gx + gw - (CharacterData.MaxStar - s + 1) * 96, gy, 88, 50);
                if (Theme.Button(sb, new string('★', s), s == _devStar ? Theme.Accent : Theme.AccentSoft, s == _devStar ? Color.white : Theme.Text, 18))
                    _devStar = s;
            }
            gy += 62;
            const int cols = 9;
            float tw = (gw - (cols - 1) * 8) / cols, th = 104;
            var chars = _gm.Db.characters.Where(c => c != null).ToList();
            for (int i = 0; i < chars.Count; i++)
            {
                var d = chars[i];
                var t = new Rect(gx + (i % cols) * (tw + 8), gy + (i / cols) * (th + 8), tw, th);
                Theme.Round(t, Color.Lerp(LineageColors.Of(d), Color.white, 0.6f), 10);
                if (d.CardArt != null) Theme.SpriteCover(new Rect(t.x + 3, t.y + 3, t.width - 6, t.height - 30), d.CardArt, 0.75f);
                Theme.Border(t, LineageColors.OfTier(d.tier), 2.5f, 10);
                Theme.Label(new Rect(t.x, t.yMax - 28, t.width, 26), GivenName(d), 14, Theme.Text, TextAnchor.MiddleCenter, true);
                if (GUI.Button(t, GUIContent.none, GUIStyle.none))
                    Toast(_gm.DevGiveUnit(d, _devStar) ? $"{GivenName(d)} {_devStar}★ 지급" : "대기석이 가득 찼어요");
            }
        }

        static bool DevToggle(Rect r, string label, bool on) =>
            Theme.Button(r, $"{label}  {(on ? "ON" : "OFF")}", on ? Theme.Accent : new Color(1f, 0.97f, 0.9f), on ? Color.white : Theme.Text, 20);

        void DrawConfirmRestart()
        {
            var r = Modal(560, 300, "재시작");
            Theme.Label(new Rect(r.x + 30, r.y + 90, r.width - 60, 60), "진행 중인 게임을 버리고 처음부터 시작할까요?", 21, Theme.Text, TextAnchor.MiddleCenter, false, true);
            if (Theme.SoftButton(new Rect(r.x + 40, r.yMax - 90, 220, 60), "취소", 22)) _popup = Popup.None;
            if (Theme.AccentButton(new Rect(r.xMax - 260, r.yMax - 90, 220, 60), "재시작", 22))
                Bootstrap.Restart(_gm);
        }

        /// <summary>조합 찾기: 모든 시너지 + 해당 캐릭터 목록 (필드에 있으면 진하게).</summary>
        void DrawCodex()
        {
            var r = Modal(1200, 860, "조합 찾기");
            var area = new Rect(r.x + 24, r.y + 80, r.width - 48, r.height - 104);

            // 도감 스크롤 (드래그/휠)
            var e = Event.current;
            if (area.Contains(e.mousePosition))
            {
                if (e.type == EventType.ScrollWheel) { _scrollTarget = 2; Scroll(-e.delta.y * 24f); e.Use(); }
                else if (e.type == EventType.MouseDrag) { _scrollTarget = 2; Scroll(e.delta.y); e.Use(); }
            }

            var fieldIds = _gm.Board.FieldUnits.Select(u => u.Data.id).ToHashSet();
            var ownedIds = _gm.Board.AllUnits.Select(u => u.Data.id).ToHashSet();

            GUI.BeginGroup(area);
            float y = -_codexScroll, w = area.width;
            foreach (var kind in new[] { SynergyKind.Lineage, SynergyKind.Trait, SynergyKind.Link })
            {
                string title = KindTitle(kind);
                Theme.Label(new Rect(4, y, w, 34), title, 22, Theme.Accent, TextAnchor.MiddleLeft, true);
                y += 38;
                foreach (var syn in _gm.Db.synergies.Where(sy => sy != null && sy.kind == kind))
                {
                    var members = Members(syn);
                    string names = string.Join("  ", members.Select(c =>
                        fieldIds.Contains(c.id) ? $"<b><color=#f06aa0>{GivenName(c)}</color></b>"
                        : ownedIds.Contains(c.id) ? $"<color=#4d3852>{GivenName(c)}</color>"
                        : $"<color=#b3a6b8>{GivenName(c)}</color>"));
                    string count = syn.kind == SynergyKind.Link ? "인연" : string.Join("/", syn.thresholds) + "명";
                    string head = $"<b>{syn.displayName}</b>  <size=16><color=#9a8aa0>{count}</color></size>";
                    string sdesc = TierText(syn, -1);
                    float h = 34 + Theme.Height(names, w - 90, 18) + Theme.Height(sdesc, w - 90, 16) + 12;

                    var row = new Rect(0, y, w, h);
                    Theme.Round(row, new Color(1, 1, 1, 0.85f), 12);
                    DrawSynergyIcon(new Rect(14, y + 12, 44, 44), syn, SynergyColor(syn));
                    Theme.Label(new Rect(72, y + 4, w - 90, 30), head, 20, Theme.Text);
                    float ny = y + 34;
                    float dh = Theme.Height(sdesc, w - 90, 16);
                    Theme.Label(new Rect(72, ny, w - 90, dh), sdesc, 16, Theme.SubText, TextAnchor.UpperLeft, false, true);
                    Theme.Label(new Rect(72, ny + dh + 2, w - 90, h), names, 18, Theme.Text, TextAnchor.UpperLeft, false, true);
                    y += h + 8;
                }
                y += 10;
            }
            GUI.EndGroup();
            _codexContentH = y + _codexScroll;
        }

        System.Collections.Generic.List<CharacterData> Members(SynergyData syn)
        {
            var all = _gm.Db.characters.Where(c => c != null);
            return syn.kind switch
            {
                SynergyKind.Lineage => all.Where(c => c.HasLineage(syn.lineage)).ToList(),
                SynergyKind.Trait => all.Where(c => c.HasTag(syn.tag)).ToList(),
                _ => new[] { syn.ownerId }.Concat(syn.memberIds).Select(id => _gm.Db.Get(id)).Where(c => c != null).ToList()
            };
        }

        static string KindTitle(SynergyKind k) =>
            k == SynergyKind.Lineage ? "계열" : k == SynergyKind.Trait ? "성향·소속" : "인연";

        /// <summary>
        /// 단계별 효과 목록 (화폐전쟁식). active = 현재 단계 (강조), -1이면 전부 회색.
        /// 인연은 "상대 · 조건" 한 줄 + 효과.
        /// </summary>
        string TierText(SynergyData d, int active)
        {
            var sb = new System.Text.StringBuilder();
            if (!string.IsNullOrEmpty(d.description)) sb.Append(d.description).Append('\n');
            if (d.kind == SynergyKind.Link)
            {
                var partners = d.memberIds.Select(id => _gm.Db.Get(id)).Where(c => c != null).Select(GivenName);
                sb.Append($"<color=#9a8aa0>{string.Join("·", partners)} · {Labels.Condition(d.condition)}</color>\n");
                string t = d.TextAt(0);
                sb.Append(active >= 0 ? $"<b><color=#d04f86>▶ {t}</color></b>" : $"<color=#9a8aa0>{t}</color>");
                return sb.ToString();
            }
            for (int i = 0; i < d.thresholds.Length; i++)
            {
                string line = $"({d.thresholds[i]}) {d.TextAt(i)}";
                if (i == active) sb.Append($"<b><color=#d04f86>▶ {line}</color></b>");
                else if (i < active) sb.Append($"<color=#7a6a80>{line}</color>");
                else sb.Append($"<color=#b3a6b8>{line}</color>");
                if (i < d.thresholds.Length - 1) sb.Append('\n');
            }
            return sb.ToString();
        }

        // ---------- 게임 종료 ----------

        void DrawGameOver()
        {
            Theme.Round(new Rect(0, 0, RefW, RefH), Theme.Dim, 0);
            var r = new Rect(RefW / 2 - 380, RefH / 2 - 250, 760, 500);
            Theme.PanelBox(r, new Color(1f, 0.98f, 0.99f), Theme.PanelBorder, 28, 3);
            Theme.Label(new Rect(r.x, r.y + 40, r.width, 90), _gm.Won ? "승리!" : "패배", 64, _gm.Won ? Theme.Accent : Theme.Text, TextAnchor.MiddleCenter, true);
            Theme.Label(new Rect(r.x, r.y + 140, r.width, 50), _gm.ResultText, 24, Theme.SubText, TextAnchor.MiddleCenter);
            Theme.Label(new Rect(r.x, r.y + 200, r.width, 50),
                $"도달 라운드 {_gm.Waves.Wave}   ·   처치 {_gm.Waves.Kills}   ·   총 피해 {Theme.Num(_gm.Dps.Total)}", 22, Theme.Text, TextAnchor.MiddleCenter, true);
            if (Theme.AccentButton(new Rect(r.center.x - 180, r.yMax - 130, 360, 90), "다시 시작", 28))
                Bootstrap.Restart(_gm);
        }

        // ---------- 공통 ----------

        static string GivenName(CharacterData d)
        {
            string n = d.displayName;
            int sp = n.LastIndexOf(' ');
            return sp >= 0 ? n.Substring(sp + 1) : n;
        }

        static string Stars(int star) => new string('★', star);
    }
}
