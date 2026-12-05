using MagicalGirlDefense.Data;
using UnityEngine;

namespace MagicalGirlDefense.Core
{
    /// <summary>
    /// 프로토타입용 자동 시작: 어떤 씬이든 Play 하면 게임이 생성됨.
    /// 정식 씬 구성(M6) 후에는 AutoStart를 제거.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            if (Resources.Load<GameDatabase>(GameDatabase.ResourcePath) == null)
            {
                Debug.LogWarning("[MagicalGirl] Tools > MagicalGirl > Import All 을 먼저 실행하세요.");
                return;
            }
            StartNew();
        }

        public static GameManager StartNew()
        {
            Time.timeScale = 1f;
            var root = new GameObject("GameRoot");
            return root.AddComponent<GameManager>();
        }

        public static void Restart(GameManager current)
        {
            Object.Destroy(current.gameObject);
            StartNew();
        }
    }
}
