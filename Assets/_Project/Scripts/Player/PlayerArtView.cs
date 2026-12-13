using UnityEngine;
using Wuxia.Core.Presentation;

namespace Wuxia.Player
{
    /// <summary>
    /// 玩家成品表现：用成品贴图与 5 段动作，按角色状态手动采样动画片段。
    /// 不用 Animator 控制器，避免为了 5 个片段去维护状态机资源；采样用 AnimationClip.SampleAnimation。
    /// @trace ART-003
    /// </summary>
    public sealed class PlayerArtView : MonoBehaviour
    {
        private const string CLIP_IDLE = "Player_Idle";
        private const string CLIP_RUN = "Player_Run";
        private const string CLIP_ATTACK = "Player_Attack01";
        private const string CLIP_SPIN = "Player_Skill_Spin";
        private const string CLIP_SWORDQI = "Player_Skill_SwordQi";

        [SerializeField] private PlayerController _controller;
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private float _moveThreshold = 0.15f;

        private AnimationClip _idle;
        private AnimationClip _run;
        private AnimationClip _attack;
        private AnimationClip _spin;
        private AnimationClip _swordQi;

        private Animation _animation;
        private string _playing;
        private AnimationClip _current;

        public string CurrentClipName { get { return _current != null ? _current.name : string.Empty; } }
        public bool HasClips { get { return _idle != null && _run != null && _attack != null; } }
        public bool IsPlayingClip { get { return _animation != null && _animation.isPlaying; } }
        public float VisualHeight { get { return _renderer != null ? _renderer.bounds.size.y : 0f; } }

        private void Awake()
        {
            if (_controller == null)
            {
                _controller = GetComponent<PlayerController>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            // 场景里若还留着程序化剪影皮肤，会在 Awake 后把贴图盖回去，这里直接移除
            SilhouetteSkin skin = GetComponent<SilhouetteSkin>();
            if (skin != null)
            {
                skin.enabled = false;
                Destroy(skin);
            }

            _idle = ArtLibrary.Clip(CLIP_IDLE);
            _run = ArtLibrary.Clip(CLIP_RUN);
            _attack = ArtLibrary.Clip(CLIP_ATTACK);
            _spin = ArtLibrary.Clip(CLIP_SPIN);
            _swordQi = ArtLibrary.Clip(CLIP_SWORDQI);

            SetupAnimation();
        }

        private void ApplyPortrait()
        {
            Sprite portrait = ArtLibrary.PlayerPortrait();
            if (portrait == null || _renderer == null)
            {
                return;
            }

            _renderer.sprite = portrait;
            // 渲染器颜色会与贴图相乘：场景里默认是墨黑，会把成品图压成剪影，必须置白
            _renderer.color = Color.white;
        }

        private void SetupAnimation()
        {
            _animation = GetComponent<Animation>();
            if (_animation == null)
            {
                _animation = gameObject.AddComponent<Animation>();
            }

            _animation.playAutomatically = false;
            AddClip(_idle);
            AddClip(_run);
            AddClip(_attack);
            AddClip(_spin);
            AddClip(_swordQi);
        }

        private void AddClip(AnimationClip clip)
        {
            if (clip == null || _animation == null)
            {
                return;
            }

            if (_animation.GetClip(clip.name) == null)
            {
                _animation.AddClip(clip, clip.name);
            }
        }

        private void Start()
        {
            // 放在 Start：确保其它组件的 Awake 都已执行完，贴图不会被覆盖
            ApplyPortrait();
        }

        private void Update()
        {
            if (_controller == null || _animation == null)
            {
                return;
            }

            if (!HasClips)
            {
                return;
            }

            AnimationClip next = SelectClip(_controller.State);
            if (next == null || next.name == _playing)
            {
                return;
            }

            _current = next;
            _playing = next.name;
            _animation.Play(_playing);
        }

        private AnimationClip SelectClip(PlayerState state)
        {
            switch (state)
            {
                case PlayerState.Attack:
                    return _attack;
                case PlayerState.Cast:
                    return _swordQi != null ? _swordQi : _attack;
                default:
                    break;
            }

            float speed = Mathf.Abs(GetComponent<Rigidbody2D>() != null
                ? GetComponent<Rigidbody2D>().velocity.x : 0f);

            return speed > _moveThreshold ? _run : _idle;
        }

        /// <summary>调试/测试：把当前片段重播一遍。</summary>
        public void Restart()
        {
            if (_animation != null && !string.IsNullOrEmpty(_playing))
            {
                _animation.Play(_playing);
            }
        }
    }
}
