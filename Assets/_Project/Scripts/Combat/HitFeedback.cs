using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 命中反馈总控：负责伤害数字的池化与派发。顿帧、震屏、墨点在 DamageResolver 里直接调用。
    /// 进 Play 时自建，不需要往场景里挂组件（避免手写 YAML）。
    /// 只对实现了 IHitReaction 的目标（敌人）显示数字，玩家受伤看血条即可。
    /// @trace NUM-001
    /// </summary>
    public sealed class HitFeedback : MonoBehaviour
    {
        private const int POOL_SIZE = 20;
        private const int HEAVY_THRESHOLD = 18;

        private static HitFeedback _instance;

        [SerializeField] private int _sortingOrder = 60;

        private DamagePopup[] _popups;
        private int _cursor;

        public static HitFeedback Instance { get { return _instance; } }

        /// <summary>当前还在飘的伤害数字数量（测试用）。</summary>
        public int ActiveCount
        {
            get
            {
                if (_popups == null)
                {
                    return 0;
                }

                int count = 0;
                for (int i = 0; i < _popups.Length; i++)
                {
                    if (_popups[i] != null && _popups[i].IsActive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int LastAmount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null)
            {
                return;
            }

            GameObject go = new GameObject("HitFeedback");
            go.AddComponent<HitFeedback>();
            Object.DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            BuildPool();
        }

        private void BuildPool()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                Debug.LogWarning("[HitFeedback] 取不到内置字体，伤害数字将不可用。");
                _popups = new DamagePopup[0];
                return;
            }

            GameObject root = new GameObject("DamagePopups");
            root.transform.SetParent(transform, false);

            _popups = new DamagePopup[POOL_SIZE];
            for (int i = 0; i < POOL_SIZE; i++)
            {
                GameObject go = new GameObject("Popup");
                go.transform.SetParent(root.transform, false);

                DamagePopup popup = go.AddComponent<DamagePopup>();
                popup.Init(font, _sortingOrder);
                popup.Hide();

                _popups[i] = popup;
            }
        }

        /// <summary>在世界坐标处冒一个伤害数字。重击（≥18）字号更大、颜色更亮。</summary>
        public void PlayDamage(Vector3 worldPosition, int amount)
        {
            if (_popups == null || _popups.Length == 0)
            {
                return;
            }

            DamagePopup target = null;
            for (int i = 0; i < _popups.Length; i++)
            {
                int index = (_cursor + i) % _popups.Length;
                if (!_popups[index].IsActive)
                {
                    target = _popups[index];
                    _cursor = (index + 1) % _popups.Length;
                    break;
                }
            }

            // 池满了就顶掉最老的一个，连击时宁可丢一个也不新建对象
            if (target == null)
            {
                target = _popups[_cursor];
                _cursor = (_cursor + 1) % _popups.Length;
            }

            // 从头顶上方冒出：接触点通常在身体中部，直接显示会压在敌人身上
            target.Show(worldPosition + Vector3.up * 0.55f, amount, amount >= HEAVY_THRESHOLD);
            LastAmount = amount;
        }
    }
}
