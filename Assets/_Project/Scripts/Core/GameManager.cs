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

        public int Coins { get; set; }
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int LastIncome { get; private set; }
        public bool GameOver { get; private set; }
        public bool Won { get; private set; }
        public string ResultText { get; private set; }

        public int FieldCapacity => Db.shop.Level(Level).fieldSlots;
        public bool IsMaxLevel => Level >= Db.shop.levels.Length;
        public int XpToNext => Db.shop.Level(Level).xpToNext;

        Transform _unitRoot;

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
            Path = new PathLoop(
                new Vector2(-4.6f, 4.6f), new Vector2(4.6f, 4.6f),
                new Vector2(4.6f, -3.0f), new Vector2(-4.6f, -3.0f));

            _unitRoot = new GameObject("Units").transform;
            _unitRoot.SetParent(transform, false);
            var enemyRoot = new GameObject("Enemies").transform;
            enemyRoot.SetParent(transform, false);

            Synergy = new SynergySystem(Db.synergies);
            Board = new Board(this, Db.shop.benchSlots);
            Waves = new WaveSystem(this, enemyRoot);
            Combat = new CombatSystem(this);
            Shop = new ShopSystem(this);

            Coins = Db.shop.startCoins;
            Shop.Refresh();

            SetupCamera();
            BuildBackground();
            gameObject.AddComponent<MagicalGirlDefense.UI.DebugHud>();
        }

        void Update()
        {
            if (GameOver) return;
            float dt = Time.deltaTime;
            Waves.Tick(dt);
            if (GameOver) return;
            foreach (var u in Board.FieldUnits.ToList()) u.Tick(dt, this);
        }

        // ---------- 유닛 ----------

        public Unit CreateUnit(CharacterData d)
        {
            var go = new GameObject(d.id);
            go.transform.SetParent(_unitRoot, false);
            var u = go.AddComponent<Unit>();
            u.Init(d, 1);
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
            Synergy.Recalculate(field);

            foreach (var u in field) { u.AuraAttackPct = 0f; u.AuraSpeedPct = 0f; }
            foreach (var buffer in field)
            {
                var t = buffer.Data.skillType;
                if (t != SkillType.AttackBuff && t != SkillType.AttackSpeedBuff) continue;
                float value = buffer.Data.skillValue * (1f + 0.5f * (buffer.Star - 1));
                float r2 = buffer.Data.skillRadius * buffer.Data.skillRadius;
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

        public void OnWaveEnd(int wave)
        {
            int bonus = Synergy.Mods.waveIncome;
            foreach (var u in Board.FieldUnits)
                if (u.Data.skillType == SkillType.GoldBuff) bonus += Mathf.RoundToInt(u.Data.skillValue * u.Star);

            LastIncome = Db.shop.WaveIncome(Coins, bonus);
            Coins += LastIncome;
            AddXp(Db.shop.xpPerWave);
        }

        public void OnBossKilled(int wave)
        {
            Coins += Db.shop.bossClearBonus;
            if (wave >= WaveTable.FinalWave) EndGame(true, "웨이브 100 클리어!");
        }

        public void Lose(string reason) => EndGame(false, reason);

        void EndGame(bool won, string text)
        {
            if (GameOver) return;
            GameOver = true;
            Won = won;
            ResultText = text;
            Time.timeScale = 1f;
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
            cam.orthographicSize = Mathf.Max(9.6f, 5.4f / cam.aspect);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.09f, 0.16f);
        }

        void BuildBackground()
        {
            var bg = new GameObject("Background").transform;
            bg.SetParent(transform, false);

            // 경로 점선
            for (float d = 0f; d < Path.Length; d += 0.35f)
                MakeQuad(bg, Path.Evaluate(d), 0.18f, new Color(1f, 1f, 1f, 0.12f), 0);

            // 필드 칸
            for (int x = 0; x < Board.Cols; x++)
            for (int y = 0; y < Board.Rows; y++)
                MakeQuad(bg, Board.CellToWorld(x, y), Board.CellSize * 0.92f, new Color(1f, 1f, 1f, 0.06f), 1);
        }

        static void MakeQuad(Transform parent, Vector2 pos, float size, Color color, int order)
        {
            var go = new GameObject("Quad");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = color;
            sr.sortingOrder = order;
        }
    }
}
