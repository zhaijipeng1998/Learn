using UnityEngine;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 远景层：远山一块剪影，压在纸白背景上，按景深 15% 不透明。
    /// 固定单屏没有滚动，所以不做视差；观感靠「层 + 透明度 + 排序」区分。
    /// 已移除竹影层：四根竖竿在单屏上读作「透明柱子」，与远景剪影的意图冲突。
    /// @trace ART-001
    /// </summary>
    public sealed class BackdropView : MonoBehaviour
    {
        private const float MOUNTAIN_Y = -1.2f;

        private void Awake()
        {
            Build();
        }

        /// <summary>远景层是否已构建（停用状态下 Awake 不执行，所以单看子块数不可靠）。</summary>
        public bool HasBuilt { get; private set; }

        public int LayerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < transform.childCount; i++)
                {
                    if (transform.GetChild(i).GetComponent<SpriteRenderer>() != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public void Build()
        {
            if (HasBuilt || transform.childCount > 0)
            {
                HasBuilt = true;
                return;
            }

            CreateLayer("Backdrop_Mountain", SilhouetteArt.Get(SilhouetteKind.Mountain), ArtPalette.Ink,
                new Vector3(0f, MOUNTAIN_Y, 0f), new Vector3(24f, 6f, 1f));
        }

        private void CreateLayer(string name, Sprite sprite, Color color, Vector3 position, Vector3 scale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = ArtPalette.WithDepth(color, ArtPalette.DEPTH_BACKGROUND);
            renderer.sortingOrder = ArtPalette.ORDER_BACKGROUND;
        }
    }
}
