using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wuxia.Editor
{
    // 这些字段名刻意保持小写：JsonUtility 按字段名匹配 JSON，清单是外部契约，
    // 改名就等于改协议，所以数据类一律镜像 wire format，不做命名转换。
    [Serializable]
    public class ArtPalette
    {
        public string paper;
        public string inkGrey;
        public string inkBlack;
        public string vermilion;
    }

    [Serializable]
    public class ArtSpriteSettings
    {
        public int pixelsPerUnit;
        public int[] cellSize;
        public float[] pivotNormalized;
        public int maxTextureSize;
        public string filterMode;
        public string compression;
    }

    [Serializable]
    public class ArtCellSize
    {
        public int[] cellSize;
    }

    [Serializable]
    public class ArtAnim
    {
        public string id;
        public string clip;
        public string atlas;
        public string framesDir;
        public int frameCount;
        public int fps;
        public int columns;
        public int rows;
        public int[] cellSize;
        public float[] pivotNormalized;
        public bool loop;
        public string note;
    }

    [Serializable]
    public class ArtPlayer
    {
        public string name;
        public float heightUnits;
        public string portrait;
        public float portraitPPU;
        public List<ArtAnim> anims = new List<ArtAnim>();
        public List<ArtAnim> projectiles = new List<ArtAnim>();
    }

    [Serializable]
    public class ArtEnemy
    {
        public string id;
        public string name;
        public int hp;
        public float moveSpeed;
        public string layer;
        public string behavior;
        public float heightUnits;
        public string portrait;
        public float portraitPPU;
    }

    [Serializable]
    public class ArtBoss
    {
        public string id;
        public string name;
        public int hp;
        public string design;
        public float heightUnits;
        public string portrait;
        public float portraitPPU;
    }

    [Serializable]
    public class ArtCharacterSet
    {
        public ArtPlayer player = new ArtPlayer();
        public List<ArtEnemy> enemies = new List<ArtEnemy>();
        public List<ArtBoss> bosses = new List<ArtBoss>();
    }

    [Serializable]
    public class ArtAudioEvent
    {
        public string id;
        public string name;
        public string file;
        public bool loop;
    }

    [Serializable]
    public class ArtAudioSet
    {
        public List<ArtAudioEvent> events = new List<ArtAudioEvent>();
    }

    [Serializable]
    public class ArtManifest
    {
        public int version;
        public string generated;
        public ArtPalette palette = new ArtPalette();
        public ArtSpriteSettings sprite = new ArtSpriteSettings();
        public ArtCharacterSet characters = new ArtCharacterSet();
        public ArtAudioSet audio = new ArtAudioSet();
    }

    /// <summary>
    /// 清单读取与查询。只读一次并缓存，避免每个贴图导入都去碰磁盘。
    /// </summary>
    public static class ArtManifestProvider
    {
        public const string ART_ROOT = "Assets/Resources/Art/";
        private const string MANIFEST_FILE = "Assets/Resources/Art/manifest.json";

        private static ArtManifest _cached;
        private static Dictionary<string, ArtAnim> _animsByAtlas;

        public static ArtManifest Load()
        {
            if (_cached != null)
            {
                return _cached;
            }

            if (!File.Exists(MANIFEST_FILE))
            {
                return null;
            }

            string json = File.ReadAllText(MANIFEST_FILE);
            _cached = JsonUtility.FromJson<ArtManifest>(json);

            _animsByAtlas = new Dictionary<string, ArtAnim>();
            if (_cached != null && _cached.characters != null && _cached.characters.player != null)
            {
                Index(_cached.characters.player.anims);
                // 投射物同样是一张切格图集，用同一套切图逻辑，只是枢轴在中心。
                Index(_cached.characters.player.projectiles);
            }

            return _cached;
        }

        private static void Index(List<ArtAnim> list)
        {
            if (list == null)
            {
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                ArtAnim anim = list[i];
                if (anim != null && !string.IsNullOrEmpty(anim.atlas))
                {
                    _animsByAtlas[ART_ROOT + anim.atlas] = anim;
                }
            }
        }

        public static ArtAnim FindAnimByAtlas(string assetPath)
        {
            Load();
            if (_animsByAtlas == null)
            {
                return null;
            }

            ArtAnim anim;
            if (_animsByAtlas.TryGetValue(assetPath, out anim))
            {
                return anim;
            }

            return null;
        }

        public static float FindPortraitPPU(string assetPath)
        {
            ArtManifest m = Load();
            if (m == null)
            {
                return 200f;
            }

            if (assetPath == ART_ROOT + m.characters.player.portrait)
            {
                return m.characters.player.portraitPPU;
            }

            for (int i = 0; i < m.characters.enemies.Count; i++)
            {
                ArtEnemy e = m.characters.enemies[i];
                if (assetPath == ART_ROOT + e.portrait)
                {
                    return e.portraitPPU;
                }
            }

            for (int i = 0; i < m.characters.bosses.Count; i++)
            {
                ArtBoss b = m.characters.bosses[i];
                if (assetPath == ART_ROOT + b.portrait)
                {
                    return b.portraitPPU;
                }
            }

            return 200f;
        }
    }
}
