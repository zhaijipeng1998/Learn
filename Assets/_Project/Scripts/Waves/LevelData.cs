using UnityEngine;

namespace Wuxia.Waves
{
    /// <summary>一关的波次序列。两关各 4 波（BOSS 留到 F 轮）。</summary>
    [CreateAssetMenu(fileName = "level_data", menuName = "Wuxia/Level Data", order = 7)]
    public sealed class LevelData : ScriptableObject
    {
        [SerializeField] private string _displayName = "第一关 · 竹径";
        [SerializeField] private WaveData[] _waves;

        public string DisplayName { get { return _displayName; } }
        public int WaveCount { get { return _waves != null ? _waves.Length : 0; } }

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
