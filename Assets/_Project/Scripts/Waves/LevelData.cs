using UnityEngine;
using Wuxia.Enemies;

namespace Wuxia.Waves
{
    /// <summary>一关的波次序列与结尾 BOSS。两关各 4 波 + 1 个 BOSS。</summary>
    [CreateAssetMenu(fileName = "level_data", menuName = "Wuxia/Level Data", order = 7)]
    public sealed class LevelData : ScriptableObject
    {
        [SerializeField] private string _displayName = "第一关 · 竹径";
        [SerializeField] private WaveData[] _waves;
        // 清完本关全部波次后进入的 BOSS（F 轮）。为空则直接进下一关。
        [SerializeField] private BossData _boss;

        public string DisplayName { get { return _displayName; } }
        public int WaveCount { get { return _waves != null ? _waves.Length : 0; } }

        public BossData Boss { get { return _boss; } }
        public bool HasBoss { get { return _boss != null; } }

        public WaveData GetWave(int index)
        {
            if (_waves == null || index < 0 || index >= _waves.Length)
            {
                return null;
            }

            return _waves[index];
        }
    }
}
