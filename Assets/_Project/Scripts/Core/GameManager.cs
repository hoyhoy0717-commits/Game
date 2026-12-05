using System.Linq;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;
using MagicalGirlDefense.Systems;
using UnityEngine;

namespace MagicalGirlDefense.Core
{
    /// <summary>
    /// 한 판의 상태와 시스템을 소유. Bootstrap이 GameRoot에 붙여 생성.
    /// 생성되는 모든 오브젝트는 이 GameObject의 자식 → 재시작 = 루트 삭제 후 재생성.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public GameDatabase Db { get; private set; }
        public System.Random Rng { get; private set; }
        public PathLoop Path { get; private set; }
        public Board Board { get; private set; }
        public ShopSystem Shop { get; private set; }
        public SynergySystem Synergy { get; private set; }
        public WaveSystem Waves { get; private set; }
        public CombatSystem Combat { get; private set; }
        public FxSystem Fx { get; private set; }
        public DpsMeter Dps { get; } = new DpsMeter();

        public int Coins { get; set; }
        public int Level { get; private set; } = 3;
        public int Xp { get; private set; }
        public int LastIncome { get; private set; }
        public bool GameOver { get; private set; }
        public bool Won { get; private set; }
        public string ResultText { get; private set; }

        // ---------- 설정 ----------
        public bool PrepEnabled { get; set; } = true;
        public TargetMode TargetMode { get; set; } = TargetMode.Boss;
        public int BackgroundIndex { get; private set; }
        public bool Paused { get; private set; }
        public int Speed { get; private set; } = 1;

        public int FieldCapacity => Db.shop.Level(Level).fieldSlots + Synergy.Mods.fieldSlot;
        public bool IsMaxLevel => Level >= Db.shop.levels.Length;
        public int XpToNext => Db.shop.Level(Level).xpToNext;

        Transform _unitRoot;
        SpriteRenderer _background;
        SpriteMask _backgroundMask;
        Rect _fittedRect;

        public static readonly Color PageColor = new Color(0.98f, 0.93f, 0.96f);

        void Awake()
        {
            Db = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            if (Db == null || Db.shop == null || Db.waveTable == null)
            {
                Debug.LogError("GameDatabase가 없어요. Tools > MagicalGirl > Import All 을 먼저 실행하세요.");
                enabled = false;
                return;
            }

            Application.targetFrameRate = 60;          // 모바일 기본 30fps → 60fps
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Rng = new System.Random();
            Path = new PathLoop(CloverPath(Board.PathHalfWidth));

            _unitRoot = new GameObject("Units").transform;
            _unitRoot.SetParent(transform, false);
            var enemyRoot = new GameObject("Enemies").transform;
            enemyRoot.SetParent(transform, false);

            Synergy = new SynergySystem(Db.synergies);
            Board = new Board(this, Db.shop.benchSlots);
            Waves = new WaveSystem(this, enemyRoot);
            Combat = new CombatSystem(this);
            Fx = new FxSystem(this, transform);
            Shop = new ShopSystem(this);

            Coins = Db.shop.startCoins;
            Level = Mathf.Clamp(Db.shop.startLevel, 1, Db.shop.levels.Length);
            Shop.Refresh();

            SetupCamera();
            BuildField();
            SetBackground(0);
            gameObject.AddComponent<MagicalGirlDefense.UI.GameHud>();
        }

        /// <summary>
        /// 田 모양 길을 한 번에 도는 네잎 경로 (왼쪽 위 모서리에서 출발).
        /// 바깥 테두리는 한 번씩, 가운데 십자 길은 두 번씩 지나며 같은 길에서는 항상 같은 방향.
        /// 가운데에서 네 갈래로 교차 → 네 구역 모두 적이 두 면 이상을 지나감.
        /// </summary>
        static Vector2[] CloverPath(float h) => new[]
        {
            new Vector2(-h, h), new Vector2(-h, 0), new Vector2(0, 0),   // 왼쪽 위 → 가운데
            new Vector2(0, h), new Vector2(h, h), new Vector2(h, 0), new Vector2(0, 0),     // 오른쪽 위 잎
            new Vector2(0, -h), new Vector2(h, -h), new Vector2(h, 0), new Vector2(0, 0),   // 오른쪽 아래 잎
            new Vector2(0, -h), new Vector2(-h, -h), new Vector2(-h, 0), new Vector2(0, 0), // 왼쪽 아래 잎
            new Vector2(0, h),                                                              // → 출발점으로
        };

        // ---------- 제작자 모드 (테스트용) ----------

        public const string DevPassword = "0717";
        /// <summary>앱을 끌 때까지 유지 (재시작해도 켜져 있음).</summary>
        public static bool DevMode { get; private set; }
        public static bool DevGodMode { get; set; }        // 패배 안 함
        public static bool DevInfiniteCoins { get; set; }  // 코인 999 유지
        /// <summary>적 체력 배율 (웨이브표 다시 만들지 않고 난이도 시험).</summary>
        public static float DevHpMul { get; set; } = 1f;

        public bool TryUnlockDev(string pin)
        {
            if (pin != DevPassword) return false;
            DevMode = true;
            return true;
        }

        public void DevLevelUp(bool max)
        {
            if (!DevMode) return;
            do { if (IsMaxLevel) break; Xp = 0; Level++; } while (max);
            OnBoardChanged();
        }

        /// <summary>원하는 캐릭터를 원하는 성급으로 대기석에 추가.</summary>
        public bool DevGiveUnit(CharacterData d, int star)
        {
            if (!DevMode) return false;
            if (star <= 1) return Board.AddNew(d);
            return Board.AddDirect(d, star);
        }

        public void DevSetSpeed(int speed)
        {
            Speed = Mathf.Clamp(speed, 1, 10);
            ApplyTimeScale();
        }

        void Update()
        {
            if (DevMode && DevInfiniteCoins && Coins < 999) Coins = 999;
            if (GameOver) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Waves.Tick(dt);
            if (GameOver) return;
            foreach (var u in Board.FieldUnits.ToList()) u.Tick(dt, this);
            Combat.Tick(dt);
            Fx.Tick(dt);
        }

        // ---------- 시간 ----------

        public void TogglePause()
        {
            Paused = !Paused;
            ApplyTimeScale();
        }

        public void CycleSpeed()
        {
            Speed = Speed >= 3 ? 1 : Speed + 1;
            ApplyTimeScale();
        }

        void ApplyTimeScale() => Time.timeScale = GameOver ? 1f : (Paused ? 0f : Speed);

        // ---------- 유닛 ----------

        public Unit CreateUnit(CharacterData d)
        {
            var go = new GameObject(d.id);
            go.transform.SetParent(_unitRoot, false);
            var u = go.AddComponent<Unit>();
            u.Init(d, 1);
            u.TargetMode = TargetMode;   // 새 유닛 기본값
            return u;
        }

        public void Sell(Unit u)
        {
            Coins += u.Data.SellValue(u.Star);
            Board.Remove(u);
            OnBoardChanged();
        }

        /// <summary>배치가 바뀔 때마다: 시너지·오라 재계산.</summary>
        public void OnBoardChanged()
        {
            var field = Board.FieldUnits.ToList();
            foreach (var u in Board.AllUnits) if (!u.OnField) u.SetForm(Lineage.None);   // 대기석 세이라는 기본 모습
            Synergy.Recalculate(field);

            foreach (var u in field) { u.AuraAttackPct = 0f; u.AuraSpeedPct = 0f; }
            foreach (var buffer in field)
            {
                var t = buffer.Skill.type;
                if (t != SkillType.AttackBuff && t != SkillType.AttackSpeedBuff) continue;
                float value = buffer.Skill.value * (1f + 0.5f * (buffer.Star - 1));
                float r2 = buffer.Skill.radius * buffer.Skill.radius;
                foreach (var other in field)
                {
                    if (other == buffer) continue;
                    if (((Vector2)(other.transform.position - buffer.transform.position)).sqrMagnitude > r2 + 0.01f) continue;
                    if (t == SkillType.AttackBuff) other.AuraAttackPct += value;
                    else other.AuraSpeedPct += value;
                }
            }
        }

        // ---------- 경제 / 레벨 ----------

        public void AddXp(int amount)
        {
            if (IsMaxLevel) return;
            Xp += amount;
            while (!IsMaxLevel && Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
            }
            if (IsMaxLevel) Xp = 0;
        }

        public int WaveEndBonus()
        {
            int bonus = Synergy.Mods.waveGold;
            foreach (var u in Board.FieldUnits)
                if (u.Data.skillType == SkillType.GoldBuff) bonus += Mathf.RoundToInt(u.Data.skillValue * u.Star);
            return bonus;
        }

        public void OnWaveStart(int wave)
        {
            // 기분파: 웨이브마다 기분이 바뀜
            if (Board.FieldUnits.Any(u => u.Data.HasTag("Moody")))
            {
                var before = Synergy.Mood;
                Synergy.RollMood(Rng);
                if (Synergy.Mood != before) Notify($"기분파: 오늘은 {Labels.Mood(Synergy.Mood)}!");
            }
            foreach (var u in Board.FieldUnits) u.OnWaveStart();
        }

        // ---------- 알림 (HUD 토스트) ----------

        public string Notice { get; private set; }
        public int NoticeId { get; private set; }

        public void Notify(string msg) { Notice = msg; NoticeId++; }

        /// <summary>예술인·서포터: N웨이브마다 선물 (코인 / 경험치 / 무작위 캐릭터).</summary>
        void Gift(int wave)
        {
            int every = Synergy.Mods.giftEvery;
            if (every <= 0 || wave % every != 0) return;
            switch (Rng.Next(3))
            {
                case 0:
                    int coins = 3 + wave / 10;
                    Coins += coins;
                    Notify($"선물 도착! 코인 +{coins}");
                    break;
                case 1:
                    AddXp(4);
                    Notify("선물 도착! 경험치 +4");
                    break;
                default:
                    var tier = Db.shop.RollTier(Mathf.Min(Level + 1, Db.shop.levels.Length), Rng);
                    var pool = Db.ByTier(tier);
                    while (pool.Count == 0 && tier > Tier.Common) pool = Db.ByTier(--tier);
                    var d = pool.Count > 0 ? pool[Rng.Next(pool.Count)] : null;
                    if (d != null && Board.CanAdd(d) && Board.AddNew(d))
                        Notify($"선물 도착! {d.displayName}");
                    else
                    {
                        Coins += 5;
                        Notify("선물 도착! (대기석이 가득 차서 코인 +5)");
                    }
                    break;
            }
        }

        // ---------- 처치 코인 ----------

        /// <summary>처치 코인의 소수 부분 (1이 넘을 때마다 1코인 지급).</summary>
        public float KillCoinProgress { get; private set; }
        public float KillCoinRate => Db.shop.killCoin + Synergy.Mods.killCoin;

        public void OnEnemyKilled(Enemy e)
        {
            // 레드: 불타던 적이 죽으면 주변으로 불이 번짐
            if (Synergy.Mods.burnSpread && e.Burning)
            {
                foreach (var n in Waves.InRadius(e.Pos, 1.2f))
                    if (n != e && n.Alive) n.ApplyBurn(e.BurnDps, 3f);
                Fx.Burst(e.Pos, 0.6f, new Color(1f, 0.5f, 0.25f));
            }

            if (e.IsBoss) return;   // 보스는 OnBossKilled 보너스
            KillCoinProgress += KillCoinRate;
            if (KillCoinProgress >= 1f)
            {
                int coins = Mathf.FloorToInt(KillCoinProgress);
                KillCoinProgress -= coins;
                Coins += coins;
                Fx.Coin(e.Pos, coins);
            }
        }

        public void OnWaveEnd(int wave)
        {
            foreach (var u in Board.FieldUnits) u.OnWaveEnd();   // 그린 성장
            LastIncome = Db.shop.WaveIncome(Coins, WaveEndBonus(), Synergy.Mods.interestCap);
            Coins += LastIncome;
            AddXp(Db.shop.xpPerWave + Synergy.Mods.xpWave);
            Gift(wave);
            Shop.OnWaveEnd();
        }

        public void OnBossKilled(int wave)
        {
            Coins += Db.shop.bossClearBonus;
            if (wave >= WaveTable.FinalWave) EndGame(true, "웨이브 100 클리어!");
        }

        public void Lose(string reason)
        {
            if (DevMode && DevGodMode) return;   // 제작자 모드 무적
            EndGame(false, reason);
        }

        void EndGame(bool won, string text)
        {
            if (GameOver) return;
            GameOver = true;
            Won = won;
            ResultText = text;
            Paused = false;
            ApplyTimeScale();
        }

        // ---------- 이미지 ----------

        public Sprite EnemySprite(WaveEntry w, int wave)
        {
            string id = w.isBoss ? w.bossId : "darkshroud_" + (1 + Mathf.Min(2, (wave - 1) / 34));
            return GameDatabase.Find(Db.enemies, id)?.sprite;
        }

        public string BackgroundName(int i) =>
            i < Db.backgrounds.Count && !string.IsNullOrEmpty(Db.backgrounds[i].displayName)
                ? Db.backgrounds[i].displayName
                : GameDatabase.BackgroundIds[i % GameDatabase.BackgroundIds.Length].name;

        public int BackgroundCount => GameDatabase.BackgroundIds.Length;

        public void SetBackground(int index)
        {
            BackgroundIndex = (index % BackgroundCount + BackgroundCount) % BackgroundCount;
            var art = BackgroundIndex < Db.backgrounds.Count ? Db.backgrounds[BackgroundIndex].sprite : null;
            _background.sprite = art != null ? art : SpriteFactory.Gradient(BackgroundIndex);
            _background.color = Color.white;
            _fittedRect = default; // 다음 Fit에서 크기 재계산
        }

        // ---------- 화면 ----------

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                // 재시작 시 삭제되지 않도록 GameRoot 밖에 생성
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = PageColor;
        }

        /// <summary>
        /// 필드 월드 영역을 화면의 screenRect(픽셀, 왼쪽 아래 원점)에 맞춤. HUD가 레이아웃 계산 후 호출.
        /// </summary>
        public void FitFieldTo(Rect screenRect)
        {
            if (screenRect == _fittedRect) return;
            _fittedRect = screenRect;
            var cam = Camera.main;
            if (cam == null || screenRect.width < 1f || screenRect.height < 1f) return;

            const float margin = 0.55f, bannerSpace = 1.15f;   // 위쪽은 보스 배너 자리
            float minX = -Board.PathHalfWidth - margin, maxX = Board.PathHalfWidth + margin;
            float minY = -Board.PathHalfHeight - margin, maxY = Board.PathHalfHeight + margin + bannerSpace;
            float worldW = maxX - minX, worldH = maxY - minY;

            float ppu = Mathf.Min(screenRect.width / worldW, screenRect.height / worldH);
            cam.orthographicSize = Screen.height / ppu / 2f;

            var center = new Vector2((minX + maxX) / 2f, (minY + maxY) / 2f);
            Vector2 offset = (screenRect.center - new Vector2(Screen.width, Screen.height) / 2f) / ppu;
            cam.transform.position = new Vector3(center.x - offset.x, center.y - offset.y, -10f);

            // 배경은 필드 패널 전체를 덮음 (이미지 비율 유지, 넘치는 부분은 패널 밖이라 HUD가 가림)
            float visW = screenRect.width / ppu, visH = screenRect.height / ppu;
            Vector2 size = _background.sprite.bounds.size;
            bool stretch = _background.sprite.texture != null && _background.sprite.texture.width <= 4;
            _backgroundMask.transform.position = center;
            _backgroundMask.transform.localScale = new Vector3(visW, visH, 1f);
            _background.transform.position = center;
            _background.transform.localScale = stretch
                ? new Vector3(visW / size.x, visH / size.y, 1f)
                : Vector3.one * Mathf.Max(visW / size.x, visH / size.y);
        }

        void BuildField()
        {
            var bg = new GameObject("Field").transform;
            bg.SetParent(transform, false);

            _background = MakeSprite(bg, SpriteFactory.Gradient(0), Vector2.zero, 1f, Color.white, -20);
            _background.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            var maskGo = new GameObject("FieldMask");
            maskGo.transform.SetParent(bg, false);
            _backgroundMask = maskGo.AddComponent<SpriteMask>();
            _backgroundMask.sprite = SpriteFactory.Square; // 64px @ 64ppu = 1 unit → scale = 월드 크기

            // 길 칸 + 이동 방향 화살표 (같은 칸을 여러 번 지나므로 칸·화살표는 한 번씩만)
            float cell = Board.CellSize;
            var tiles = new System.Collections.Generic.HashSet<Vector2Int>();
            var arrows = new System.Collections.Generic.HashSet<Vector2Int>();
            int steps = Mathf.RoundToInt(Path.Length / cell);
            for (int i = 0; i < steps; i++)
            {
                float d = i * cell + cell * 0.5f;               // 칸 사이 중간에 화살표
                Vector2 tile = Path.Evaluate(i * cell);
                var key = Vector2Int.RoundToInt(tile);
                if (tiles.Add(key))
                    MakeSprite(bg, SpriteFactory.RoundedSquare, tile, cell * 0.94f, new Color(1f, 0.85f, 0.93f, 0.45f), -10);

                Vector2 p = Path.Evaluate(d);
                Vector2 dir = (Path.Evaluate(d + 0.05f) - p).normalized;
                if (!arrows.Add(Vector2Int.RoundToInt(p * 2f))) continue;
                var arrow = MakeSprite(bg, SpriteFactory.Triangle, p, cell * 0.26f, new Color(0.55f, 0.35f, 0.55f, 0.45f), -9);
                arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            }

            // 배치 칸 (3×3 구역 4곳, 구역마다 살짝 다른 색)
            var zoneTint = new[]
            {
                new Color(1f, 0.92f, 0.97f, 0.5f), new Color(0.93f, 0.95f, 1f, 0.5f),
                new Color(0.93f, 1f, 0.95f, 0.5f), new Color(1f, 0.97f, 0.9f, 0.5f),
            };
            for (int x = 0; x < Board.Cols; x++)
            for (int y = 0; y < Board.Rows; y++)
                if (Board.Placeable(x, y))
                    MakeSprite(bg, SpriteFactory.RoundedSquare, Board.CellToWorld(x, y), cell * 0.94f, zoneTint[Board.ZoneOf(x, y)], -10);
        }

        static SpriteRenderer MakeSprite(Transform parent, Sprite sprite, Vector2 pos, float size, Color color, int order)
        {
            var go = new GameObject(sprite.name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Vector2 b = sprite.bounds.size;
            go.transform.localScale = Vector3.one * size / Mathf.Max(0.01f, Mathf.Max(b.x, b.y));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
