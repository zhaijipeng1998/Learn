using UnityEngine;
using Wuxia.Combat;
using Wuxia.Player;
using Wuxia.Core.Presentation;
using Wuxia.Skills;

namespace Wuxia.Core.Audio
{
    /// <summary>
    /// 音效总控：6 个事件（命中 / 受击 / 冲刺 / 跳跃 / 技能 / 升级）。
    /// 波形在运行时合成（AudioClip.Create），不新增任何音频文件；
    /// 以后接真素材时，把 _overrideXxx 填上即可，事件与调用点都不用改。
    /// @trace AUDIO-001
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private const int SAMPLE_RATE = 44100;

        [SerializeField] private PlayerController _player;
        [SerializeField] private Health _playerHealth;
        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private PlayerJump _jump;
        [SerializeField] private PlayerSkillCaster _caster;
        [SerializeField] private UpgradeController _upgrade;
        [SerializeField] private float _volume = 0.5f;

        private AudioSource _source;
        private AudioClip _hit;
        private AudioClip _hurt;
        private AudioClip _dash;
        private AudioClip _jumpClip;
        private AudioClip _skill;
        private AudioClip _upgradeClip;
        private AudioClip _phase;

        public bool IsReady { get { return _hit != null && _hurt != null && _dash != null
            && _jumpClip != null && _skill != null && _upgradeClip != null; } }

        public int ClipCount
        {
            get
            {
                int count = 0;
                if (_hit != null) { count++; }
                if (_hurt != null) { count++; }
                if (_dash != null) { count++; }
                if (_jumpClip != null) { count++; }
                if (_skill != null) { count++; }
                if (_upgradeClip != null) { count++; }
                return count;
            }
        }

        private void Awake()
        {
            if (_player == null)
            {
                _player = FindObjectOfType<PlayerController>();
            }

            if (_player != null)
            {
                if (_playerHealth == null) { _playerHealth = _player.GetComponent<Health>(); }
                if (_combat == null) { _combat = _player.GetComponent<PlayerCombat>(); }
                if (_jump == null) { _jump = _player.GetComponent<PlayerJump>(); }
                if (_caster == null) { _caster = _player.GetComponent<PlayerSkillCaster>(); }
            }

            if (_upgrade == null)
            {
                _upgrade = FindObjectOfType<UpgradeController>();
            }

            BuildClips();
        }

        private void OnEnable()
        {
            if (_combat != null) { _combat.OnHitLanded += HandleHit; }
            if (_playerHealth != null) { _playerHealth.OnDamaged += HandleHurt; }
            if (_player != null) { _player.OnDashStarted += PlayDash; }
            if (_jump != null) { _jump.OnJumped += PlayJump; }
            if (_caster != null) { _caster.OnCastStarted += PlaySkill; }
            if (_upgrade != null) { _upgrade.OnUpgradePicked += PlayUpgrade; }
        }

        private void OnDisable()
        {
            if (_combat != null) { _combat.OnHitLanded -= HandleHit; }
            if (_playerHealth != null) { _playerHealth.OnDamaged -= HandleHurt; }
            if (_player != null) { _player.OnDashStarted -= PlayDash; }
            if (_jump != null) { _jump.OnJumped -= PlayJump; }
            if (_caster != null) { _caster.OnCastStarted -= PlaySkill; }
            if (_upgrade != null) { _upgrade.OnUpgradePicked -= PlayUpgrade; }
        }

        private void HandleHit(DamageInfo info)
        {
            Play(_hit);
        }

        private void HandleHurt(int amount)
        {
            Play(_hurt);
        }

        public void PlayDash() { Play(_dash); }
        public void PlayJump() { Play(_jumpClip); }
        public void PlaySkill() { Play(_skill); }
        public void PlayUpgrade() { Play(_upgradeClip); }
        public void PlayBossPhase() { Play(_phase); }
        public bool UsesArtAudio { get { return _hit != null && _hurt != null && _skill != null; } }

        private void Play(AudioClip clip)
        {
            if (clip == null || _volume <= 0f)
            {
                return;
            }

            if (_source == null)
            {
                _source = GetComponent<AudioSource>();
                if (_source == null)
                {
                    _source = gameObject.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.spatialBlend = 0f;
                }
            }

            _source.PlayOneShot(clip, _volume);
        }

        // ---------------- 波形合成 ----------------

        private void BuildClips()
        {
            // 有成品音效就用成品；没有才回落到运行时合成（换素材不用改代码）
            AudioClip hitArt = ArtLibrary.Sfx("sfx_attack_hit");
            AudioClip hurtArt = ArtLibrary.Sfx("sfx_player_hurt");
            AudioClip dashArt = ArtLibrary.Sfx("sfx_dash");
            AudioClip jumpArt = ArtLibrary.Sfx("sfx_level_up");
            AudioClip skillArt = ArtLibrary.Sfx("sfx_skill_cast");
            AudioClip upgradeArt = ArtLibrary.Sfx("sfx_level_up");
            AudioClip phaseArt = ArtLibrary.Sfx("sfx_boss_phase");

            if (hitArt != null) { _hit = hitArt; }
            if (hurtArt != null) { _hurt = hurtArt; }
            if (dashArt != null) { _dash = dashArt; }
            if (jumpArt != null) { _jumpClip = jumpArt; }
            if (skillArt != null) { _skill = skillArt; }
            if (upgradeArt != null) { _upgradeClip = upgradeArt; }
            _phase = phaseArt;

            if (_hit != null) { return; }

            _hit = MakeClip("sfx_hit", 0.12f, delegate (float t)
            {
                return Noise(t * 7f) * Envelope(t, 0.12f, 40f) * 0.7f + Sine(t, 180f) * Envelope(t, 0.12f, 28f) * 0.6f;
            });

            _hurt = MakeClip("sfx_hurt", 0.28f, delegate (float t)
            {
                float frequency = Mathf.Lerp(320f, 110f, Mathf.Clamp01(t / 0.28f));
                return Sine(t, frequency) * Envelope(t, 0.28f, 9f) * 0.8f;
            });

            _dash = MakeClip("sfx_dash", 0.18f, delegate (float t)
            {
                return Noise(t * 11f) * Envelope(t, 0.18f, 16f) * 0.8f;
            });

            _jumpClip = MakeClip("sfx_jump", 0.16f, delegate (float t)
            {
                float frequency = Mathf.Lerp(420f, 720f, Mathf.Clamp01(t / 0.16f));
                return Sine(t, frequency) * Envelope(t, 0.16f, 18f) * 0.7f;
            });

            _skill = MakeClip("sfx_skill", 0.30f, delegate (float t)
            {
                return (Sine(t, 520f) + Sine(t, 780f) * 0.6f) * Envelope(t, 0.30f, 8f) * 0.55f;
            });

            _upgradeClip = MakeClip("sfx_upgrade", 0.45f, delegate (float t)
            {
                // 三音上行：523 / 659 / 784
                float step = Mathf.FloorToInt(t / 0.15f);
                float frequency = step <= 0 ? 523f : (step == 1 ? 659f : 784f);
                return Sine(t, frequency) * Envelope(t, 0.45f, 5f) * 0.6f;
            });
        }

        private static AudioClip MakeClip(string name, float seconds, System.Func<float, float> wave)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * seconds));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                data[i] = Mathf.Clamp(wave(t), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sine(float t, float frequency)
        {
            return Mathf.Sin(2f * Mathf.PI * frequency * t);
        }

        /// <summary>廉价噪声：用正弦叠加模拟，确定性可复现（不用 Random，避免每次不同）。</summary>
        private static float Noise(float t)
        {
            return Mathf.Sin(t * 127.1f) * 0.5f + Mathf.Sin(t * 311.7f) * 0.3f + Mathf.Sin(t * 74.3f) * 0.2f;
        }

        private static float Envelope(float t, float duration, float decay)
        {
            float attack = Mathf.Clamp01(t / 0.005f);
            return attack * Mathf.Exp(-decay * t) * (t < duration ? 1f : 0f);
        }

        /// <summary>调试/测试：把 6 个音效各播一次，确认都有声音。</summary>
        public void PlayAllForTest()
        {
            PlayDash();
            PlayJump();
            PlaySkill();
            PlayHit();
            PlayHurt();
            PlayUpgrade();
        }

        public void PlayHit() { Play(_hit); }
        public void PlayHurt() { Play(_hurt); }
    }
}
