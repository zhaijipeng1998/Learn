using System.Collections.Generic;
using UnityEngine;

namespace Wuxia.Core.Presentation
{
    public enum SilhouetteKind
    {
        Hero = 0,
        Saber = 1,
        Shield = 2,
        Dart = 3,
        Swordsman = 4,
        Archer = 5,
        ArrayMaster = 6,
        BossBamboo = 7,
        BossSword = 8,
        InkDrop = 9,
        BladeQi = 10,
        ArrayRing = 11,
        Mountain = 12,
        Bamboo = 13
    }

    /// <summary>
    /// 程序化水墨剪影：不依赖任何美术文件，用几何形状在内存里画纹理。
    /// 贴图只承载「形状 + alpha」，颜色由渲染器的 color 叠四色板，所以一套剪影可复用到多色。
    /// 这仍是占位级美术（能看出人形与兵器，但不是成品插画），美术轮可直接替换。
    /// @trace ART-001
    /// </summary>
    public static class SilhouetteArt
    {
        private const int TEXTURE_SIZE = 128;
        private const int EFFECT_SIZE = 64;

        private static readonly Dictionary<SilhouetteKind, Sprite> CACHE = new Dictionary<SilhouetteKind, Sprite>();

        public static Sprite Get(SilhouetteKind kind)
        {
            Sprite cached;
            if (CACHE.TryGetValue(kind, out cached) && cached != null)
            {
                return cached;
            }

            Sprite sprite = Build(kind);
            CACHE[kind] = sprite;
            return sprite;
        }

        private static Sprite Build(SilhouetteKind kind)
        {
            switch (kind)
            {
                case SilhouetteKind.InkDrop:
                    return BuildEffect(kind, EffectSize(kind), DrawInkDrop);
                case SilhouetteKind.BladeQi:
                    return BuildEffect(kind, EffectSize(kind), DrawBladeQi);
                case SilhouetteKind.ArrayRing:
                    return BuildEffect(kind, EffectSize(kind), DrawArrayRing);
                case SilhouetteKind.Mountain:
                    return BuildEffect(kind, 256, DrawMountain);
                case SilhouetteKind.Bamboo:
                    return BuildEffect(kind, 256, DrawBamboo);
                default:
                    return BuildCharacter(kind);
            }
        }

        private static int EffectSize(SilhouetteKind kind)
        {
            return kind == SilhouetteKind.Mountain || kind == SilhouetteKind.Bamboo ? 256 : EFFECT_SIZE;
        }

        private static Sprite BuildEffect(SilhouetteKind kind, int size, System.Action<Color32[], int> draw)
        {
            Color32[] pixels = NewBuffer(size);
            draw(pixels, size);
            return ToSprite(pixels, size, kind.ToString(), size);
        }

        // ---------------- 人物 ----------------

        private static Sprite BuildCharacter(SilhouetteKind kind)
        {
            int size = TEXTURE_SIZE;
            Color32[] pixels = NewBuffer(size);

            float headY = 0.66f;
            float headRadius = 0.17f;
            if (kind == SilhouetteKind.BossBamboo || kind == SilhouetteKind.BossSword)
            {
                headY = 0.70f;
                headRadius = 0.19f;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 2f - 1f;
                    float py = (y + 0.5f) / size * 2f - 1f;
                    bool solid = false;

                    // 头 + 躯干 + 双腿：所有人形共用的骨架
                    solid |= Circle(px, py, 0f, headY, headRadius);
                    solid |= Capsule(px, py, 0f, headY - 0.16f, 0f, -0.02f, 0.13f);
                    solid |= Capsule(px, py, -0.07f, -0.05f, -0.14f, -0.97f, 0.075f);
                    solid |= Capsule(px, py, 0.07f, -0.05f, 0.14f, -0.97f, 0.075f);

                    switch (kind)
                    {
                        case SilhouetteKind.Hero:
                            solid |= Capsule(px, py, 0.10f, 0.34f, 0.30f, 0.06f, 0.06f);
                            solid |= Capsule(px, py, 0.30f, 0.06f, 0.58f, -0.34f, 0.035f);
                            break;
                        case SilhouetteKind.Saber:
                            solid |= Capsule(px, py, 0.10f, 0.32f, 0.34f, 0.02f, 0.06f);
                            solid |= Capsule(px, py, 0.34f, 0.02f, 0.62f, -0.30f, 0.04f);
                            break;
                        case SilhouetteKind.Shield:
                            solid |= Capsule(px, py, 0.10f, 0.30f, 0.26f, 0.02f, 0.06f);
                            solid |= Rect(px, py, -0.42f, -0.06f, -0.18f, 0.44f);
                            solid |= Capsule(px, py, 0.26f, 0.02f, 0.46f, -0.28f, 0.035f);
                            break;
                        case SilhouetteKind.Dart:
                            solid |= Capsule(px, py, 0.10f, 0.30f, 0.32f, 0.16f, 0.055f);
                            solid |= Capsule(px, py, 0.32f, 0.16f, 0.5f, 0.20f, 0.028f);
                            break;
                        case SilhouetteKind.Swordsman:
                            solid |= Capsule(px, py, 0.10f, 0.34f, 0.32f, 0.10f, 0.06f);
                            solid |= Capsule(px, py, 0.32f, 0.10f, 0.54f, 0.42f, 0.03f);
                            break;
                        case SilhouetteKind.Archer:
                            solid |= Capsule(px, py, 0.10f, 0.30f, 0.30f, 0.10f, 0.055f);
                            solid |= Arc(px, py, 0.40f, 0.16f, 0.30f, 0.055f);
                            break;
                        case SilhouetteKind.ArrayMaster:
                            solid |= Triangle(px, py, 0f, 0.48f, -0.26f, -0.97f, 0.26f, -0.97f);
                            solid |= Capsule(px, py, 0.12f, 0.34f, 0.36f, 0.30f, 0.04f);
                            break;
                        case SilhouetteKind.BossBamboo:
                            solid |= Triangle(px, py, 0f, 0.52f, -0.34f, -0.97f, 0.34f, -0.97f);
                            solid |= Capsule(px, py, 0.12f, 0.36f, 0.36f, 0.04f, 0.07f);
                            solid |= Capsule(px, py, 0.36f, 0.04f, 0.78f, -0.42f, 0.05f);
                            break;
                        case SilhouetteKind.BossSword:
                            solid |= Triangle(px, py, 0f, 0.54f, -0.30f, -0.97f, 0.30f, -0.97f);
                            solid |= Capsule(px, py, 0.12f, 0.36f, 0.34f, 0.12f, 0.07f);
                            solid |= Capsule(px, py, 0.34f, 0.12f, 0.62f, 0.56f, 0.045f);
                            solid |= Capsule(px, py, -0.12f, 0.36f, -0.30f, 0.02f, 0.055f);
                            break;
                    }

                    if (solid)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }

            return ToSprite(pixels, size, kind.ToString(), size);
        }

        // ---------------- 特效 ----------------

        private static void DrawInkDrop(Color32[] pixels, int size)
        {
            float seed = 0.37f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 2f - 1f;
                    float py = (y + 0.5f) / size * 2f - 1f;
                    float angle = Mathf.Atan2(py, px);
                    float radius = 0.55f + 0.18f * Mathf.Sin(angle * 3f + seed) + 0.1f * Mathf.Sin(angle * 7f);
                    float distance = Mathf.Sqrt(px * px + py * py);
                    if (distance <= radius)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }
        }

        private static void DrawBladeQi(Color32[] pixels, int size)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 2f - 1f;
                    float py = (y + 0.5f) / size * 2f - 1f;
                    // 弯月形刀气：外弧减内弧
                    float outer = 1f - Mathf.Abs(0.35f - Mathf.Sqrt((px + 0.35f) * (px + 0.35f) + py * py));
                    float inner = 1f - Mathf.Abs(0.62f - Mathf.Sqrt((px + 0.35f) * (px + 0.35f) + py * py));
                    if (outer > 0.82f && inner < 0.93f && px > -0.2f)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }
        }

        private static void DrawArrayRing(Color32[] pixels, int size)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 2f - 1f;
                    float py = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(px * px + py * py);
                    bool ring = distance > 0.78f && distance < 0.95f;
                    bool cross = (Mathf.Abs(px) < 0.03f && distance < 0.78f) || (Mathf.Abs(py) < 0.03f && distance < 0.78f);
                    if (ring || cross)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }
        }

        private static void DrawMountain(Color32[] pixels, int size)
        {
            for (int x = 0; x < size; x++)
            {
                float t = (x + 0.5f) / size;
                float height = 0.30f + 0.18f * Mathf.Sin(t * Mathf.PI * 2.2f) + 0.08f * Mathf.Sin(t * Mathf.PI * 5f + 1.1f);
                int top = Mathf.RoundToInt(height * size);

                for (int y = 0; y < top; y++)
                {
                    pixels[y * size + x] = new Color32(255, 255, 255, 255);
                }
            }
        }

        private static void DrawBamboo(Color32[] pixels, int size)
        {
            for (int stalk = 0; stalk < 4; stalk++)
            {
                float centerX = 0.12f + stalk * 0.24f;
                float width = 0.018f + 0.006f * (stalk % 2);
                int x0 = Mathf.RoundToInt((centerX - width) * size);
                int x1 = Mathf.RoundToInt((centerX + width) * size);
                float top = 0.55f + 0.12f * Mathf.Sin(stalk * 1.7f);

                for (int x = x0; x <= x1 && x < size; x++)
                {
                    if (x < 0)
                    {
                        continue;
                    }

                    int yTop = Mathf.RoundToInt(top * size);
                    for (int y = 0; y < yTop; y++)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }
        }

        // ---------------- 几何工具 ----------------

        private static bool Circle(float px, float py, float cx, float cy, float radius)
        {
            float dx = px - cx;
            float dy = py - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        private static bool Rect(float px, float py, float x0, float y0, float x1, float y1)
        {
            return px >= x0 && px <= x1 && py >= y0 && py <= y1;
        }

        private static bool Capsule(float px, float py, float ax, float ay, float bx, float by, float radius)
        {
            float abx = bx - ax;
            float aby = by - ay;
            float apx = px - ax;
            float apy = py - ay;
            float lengthSq = abx * abx + aby * aby;
            float t = lengthSq > 0.0001f ? Mathf.Clamp01((apx * abx + apy * aby) / lengthSq) : 0f;
            float dx = apx - abx * t;
            float dy = apy - aby * t;
            return dx * dx + dy * dy <= radius * radius;
        }

        private static bool Triangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by);
            float d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy);
            float d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        private static bool Arc(float px, float py, float cx, float cy, float radius, float thickness)
        {
            float dx = px - cx;
            float dy = py - cy;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            if (Mathf.Abs(distance - radius) > thickness)
            {
                return false;
            }

            return px > cx - radius * 0.2f;
        }

        private static Color32[] NewBuffer(int size)
        {
            return new Color32[size * size];
        }

        private static Sprite ToSprite(Color32[] pixels, int size, string name, float pixelsPerUnit)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = "Silhouette_" + name;
            return sprite;
        }
    }
}
