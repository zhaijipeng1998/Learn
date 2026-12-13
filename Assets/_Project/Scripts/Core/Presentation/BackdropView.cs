using UnityEngine;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 远景层：远山 + 竹影两块剪影，压在纸白背景上，按景深 15% 不透明。
    /// 固定单屏没有滚动，所以不做视差；观感靠「层 + 透明度 + 排序」区分。
    /// @trace ART-001
    /// </summary>
    public sealed class BackdropView : MonoBehaviour
    {
        private const float MOUNTAIN_Y = -1.2f;
        private const float BAMBOO_Y = -0.4f;

        private void Awake()
        {
            Build();
        }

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
            if (transform.childCount > 0)
            {
                return;
            }

            CreateLayer("Backdrop_Mountain", SilhouetteArt.Get(SilhouetteKind.Mountain), ArtPalette.Ink,
                new Vector3(0f, MOUNTAIN_Y, 0f), new Vector3(24f, 6f, 1f));

            CreateLayer("Backdrop_Bamboo", SilhouetteArt.Get(SilhouetteKind.Bamboo), ArtPalette.Gray,
                new Vector3(0f, BAMBOO_Y, 0f), new Vector3(24f, 8f, 1f));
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
