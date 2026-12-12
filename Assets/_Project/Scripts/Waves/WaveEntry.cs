using System;
using UnityEngine;
using Wuxia.Enemies;

namespace Wuxia.Waves
{
    /// <summary>一波里的一种敌人与其数量。波次配置的最小单元。</summary>
    [Serializable]
    public sealed class WaveEntry
    {
        [SerializeField] private EnemyData _enemy;
        [SerializeField] private int _count = 1;

        public EnemyData Enemy { get { return _enemy; } }
        public int Count { get { return _count; } }
    }
}
