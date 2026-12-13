using UnityEngine;
using Wuxia.Enemies;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 成品素材库：统一从 Resources/Art 下按名加载，取不到就回落到程序化剪影。
    /// 这样「美术导入」与「代码引用」解耦：美术只要按约定路径放文件，不用改代码。
    /// @trace ART-003
    /// </summary>
    public static class ArtLibrary
    {
        private const string ROOT = "Art/";
        private const string ENEMY_DIR = ROOT + "characters/enemies/";
        private const string BOSS_DIR = ROOT + "characters/bosses/";
        private const string PLAYER_DIR = ROOT + "characters/player/";
        private const string CLIP_DIR = ROOT + "Generated/Clips/";
        private const string SFX_DIR = ROOT + "audio/sfx/";

        public static Sprite PlayerPortrait()
        {
            return LoadSprite(PLAYER_DIR + "portrait_side");
        }

        /// <summary>六种敌人与两种 BOSS 的成品剪影；文件名与 manifest 里的一致。</summary>
        public static Sprite EnemySprite(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Saber:
                    return LoadSprite(ENEMY_DIR + "bladesman_side");
                case EnemyKind.Shield:
                    return LoadSprite(ENEMY_DIR + "shieldguard_side");
                case EnemyKind.Dart:
                    return LoadSprite(ENEMY_DIR + "dartsman_side");
                case EnemyKind.Swordsman:
                    return LoadSprite(ENEMY_DIR + "swordservant_side");
                case EnemyKind.Archer:
                    return LoadSprite(ENEMY_DIR + "archer_side");
                case EnemyKind.ArrayMaster:
                    return LoadSprite(ENEMY_DIR + "formation_master_side");
                default:
                    return null;
            }
        }

        public static Sprite BossSprite(BossKind kind)
        {
            return LoadSprite(BOSS_DIR + (kind == BossKind.BambooBlade
                ? "boss_bamboo_blade_side" : "boss_gate_sword_lord_side"));
        }

        public static AnimationClip Clip(string clipName)
        {
            return Resources.Load<AnimationClip>(CLIP_DIR + clipName);
        }

        public static AudioClip Sfx(string fileName)
        {
            return Resources.Load<AudioClip>(SFX_DIR + fileName);
        }

        public static Sprite LoadSprite(string path)
        {
            return Resources.Load<Sprite>(path);
        }
    }
}
