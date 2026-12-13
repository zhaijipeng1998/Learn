using UnityEngine;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 给场景里常驻的角色贴程序化剪影（玩家的 Sprite 在场景里，无法直接序列化运行时贴图，
    /// 所以改由这个组件在 Awake 里贴）。
    /// @trace ART-001
    /// </summary>
    public sealed class SilhouetteSkin : MonoBehaviour
    {
        [SerializeField] private SilhouetteKind _kind = SilhouetteKind.Hero;
        [SerializeField] private int _sortingOrder = 30;

        private void Awake()
        {
            Apply();
        }

        /// <summary>编辑器升级用：设置种类。</summary>
        public void SetKind(SilhouetteKind kind)
        {
            _kind = kind;
        }

        public void Apply()
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (renderer == null)
            {
                return;
            }

            renderer.sprite = SilhouetteArt.Get(_kind);
            renderer.sortingOrder = _sortingOrder;
        }
    }
}
