using UnityEngine;

namespace Wuxia.Waves
{
    /// <summary>
    /// 一波敌人的配置：有哪些敌人、各几个、同屏上限、每批刷几只。
    /// 同屏上限与分批是已经拍板的规则（避免第 4 波 8 只同时围殴）。
    /// @trace MECH-006
    /// </summary>
    [CreateAssetMenu(fileName = "wave_data", menuName = "Wuxia/Wave Data", order = 6)]
    public sealed class WaveData : ScriptableObject
    {
        [SerializeField] private string _displayName = "第 1 波";
        [SerializeField] private WaveEntry[] _entries;
        [SerializeField] private int _maxAlive = 5;
        [SerializeField] private int _batchSize = 2;
        [SerializeField] private float _spawnInterval = 0.45f;

        public string DisplayName { get { return _displayName; } }
        public WaveEntry[] Entries { get { return _entries; } }
        public int MaxAlive { get { return _maxAlive; } }
        public int BatchSize { get { return _batchSize; } }
        public float SpawnInterval { get { return _spawnInterval; } }

        /// <summary>这一波总共有多少敌人（用于 UI 进度）。</summary>
        public int TotalCount
        {
            get
            {
                if (_entries == null)
                {
                    return 0;
                }

                int total = 0;
                for (int i = 0; i < _entries.Length; i++)
                {
                    if (_entries[i] != null && _entries[i].Enemy != null)
                    {
                        total += _entries[i].Count;
                    }
                }

                return total;
            }
        }

        private void OnValidate()
        {
            _maxAlive = Mathf.Max(1, _maxAlive);
            _batchSize = Mathf.Max(1, _batchSize);
            _spawnInterval = Mathf.Max(0.05f, _spawnInterval);
        }
    }
}
