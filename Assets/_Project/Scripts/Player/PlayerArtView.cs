using UnityEngine;
using Wuxia.Core.Presentation;

namespace Wuxia.Player
{
    /// <summary>
    /// 玩家成品表现：直接按帧率翻图集帧，不依赖 Animator / Animation 组件。
    /// 帧序列从 Resources 读切片（atlas_00…），帧率取 manifest 的 fps，
    /// 换图或补帧都只是换素材，不用改控制器资源。
    /// @trace ART-003
    /// </summary>
    public sealed class PlayerArtView : MonoBehaviour
    {
        private const string IDLE_ATLAS = "Art/characters/player/anim/idle/atlas";
        private const string RUN_ATLAS = "Art/characters/player/anim/run/atlas";
        private const string ATTACK_ATLAS = "Art/characters/player/anim/attack/atlas";
        private const string SPIN_ATLAS = "Art/characters/player/anim/spin/atlas";
        private const string SWORDQI_ATLAS = "Art/characters/player/anim/swordqi/atlas";

        // 帧率来自 manifest：idle 24 / run 12 / attack 12 / spin 24 / swordqi 24
        private const float IDLE_FPS = 24f;
        private const float RUN_FPS = 12f;
        private const float ATTACK_FPS = 12f;
        private const float SWORDQI_FPS = 24f;
        // 攻击动作按需求从攻击素材里抽 8 帧（54 帧里等距取样）
        private const int ATTACK_FRAME_COUNT = 8;

        [SerializeField] private PlayerController _controller;
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private float _moveThreshold = 0.15f;

        private Sprite[] _idleFrames;
        private Sprite[] _runFrames;
        private Sprite[] _attackFrames;
        private Sprite[] _swordQiFrames;

        [SerializeField] private bool _useFrameAnimation;
        private Sprite _portrait;
        private Transform _visual;
        private SpriteRenderer _visualRenderer;
        private Vector3 _baseScale = Vector3.one;
        private float _motionTime;

        private Sprite[] _currentFrames;
        private float _currentFps = 12f;
        private float _timer;
        private int _index = -1;

        public bool HasClips
        {
            get { return _idleFrames != null && _idleFrames.Length > 0 && _runFrames != null && _runFrames.Length > 0; }
        }

        public string CurrentClipName { get { return _currentFrames != null ? _currentFrames.Length + " 帧" : "无"; } }
        public bool IsPlayingClip { get { return _currentFrames != null && _currentFrames.Length > 1; } }
        public float VisualHeight { get { return _renderer != null ? _renderer.bounds.size.y : 0f; } }
        public Sprite CurrentSprite { get { return _renderer != null ? _renderer.sprite : null; } }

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

            _portrait = ArtLibrary.PlayerPortrait();
            _baseScale = Vector3.one;
            EnsureVisual();
            _idleFrames = LoadFrames(IDLE_ATLAS);
            _runFrames = LoadFrames(RUN_ATLAS);
            _attackFrames = BuildSubset(LoadFrames(ATTACK_ATLAS), ATTACK_FRAME_COUNT);
            _swordQiFrames = LoadFrames(SWORDQI_ATLAS);
        }

        /// <summary>
        /// 画面放到子节点：玩家实体的缩放/位置由物理与碰撞体决定，
        /// 动画只改子节点，才不会把碰撞体一起拉变形。
        /// </summary>
        private void EnsureVisual()
        {
            Transform existing = transform.Find("Visual");
            if (existing == null)
            {
                GameObject go = new GameObject("Visual");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, -0.5f, 0f);
                _visual = go.transform;
            }
            else
            {
                _visual = existing;
            }

            _visualRenderer = _visual.GetComponent<SpriteRenderer>();
            if (_visualRenderer == null)
            {
                _visualRenderer = _visual.gameObject.AddComponent<SpriteRenderer>();
            }

            if (_renderer != null)
            {
                _visualRenderer.sortingOrder = _renderer.sortingOrder;
                _renderer.enabled = false;
            }
        }

        private void Start()
        {
            // 所有 Awake 跑完后再定初始画面，避免被别的组件覆盖
            if (_renderer != null)
            {
                _renderer.color = Color.white;
            }

            if (!_useFrameAnimation && _portrait != null)
            {
                if (_visualRenderer != null)
                {
                    _visualRenderer.sprite = _portrait;
                    _visualRenderer.color = Color.white;
                }

                return;
            }

            Apply(SelectFrames(_controller != null ? _controller.State : PlayerState.Idle), true);
        }

        private void Update()
        {
            if (!_useFrameAnimation && _portrait != null)
            {
                TickProcedural();
                return;
            }

            if (HasClips)
            {
                Apply(SelectFrames(_controller != null ? _controller.State : PlayerState.Idle), false);
            }
        }

        /// <summary>
        /// 程序化动作：素材的动作图集是全黑剪影，无法出颜色，
        /// 这里用立绘做「呼吸 / 跑动起伏 / 出招前冲」的形变，保证看得见动作且有颜色。
        /// 换到有颜色的动作图集后，把 _useFrameAnimation 勾上即可切回逐帧播放。
        /// </summary>
        private void TickProcedural()
        {
            if (_renderer == null || _controller == null)
            {
                return;
            }

            PlayerState state = _controller.State;
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            float speed = body != null ? Mathf.Abs(body.velocity.x) : 0f;
            bool moving = speed > _moveThreshold;
            bool grounded = state == PlayerState.Idle || state == PlayerState.Run || state == PlayerState.Attack;

            float rate = state == PlayerState.Attack ? 14f : (moving ? 9f : 2.4f);
            _motionTime += Time.deltaTime * rate;

            float bob = Mathf.Sin(_motionTime) * (moving ? 0.045f : 0.02f);
            float squash = state == PlayerState.Attack
                ? Mathf.Abs(Mathf.Sin(_motionTime * 1.4f)) * 0.1f
                : 0f;
            float lean = moving ? Mathf.Sin(_motionTime * 0.5f) * 2.5f : 0f;

            // 只动缩放：改 position/rotation 会和刚体与碰撞体打架（被物理拉回、抖动）
            if (_visual != null)
            {
                float stretch = 1f + bob * 0.6f;
                // 子节点缩放在实体范围内换算：实体 scale 已含体型，这里只做相对形变
                Vector3 parentScale = transform.localScale;
                _visual.localScale = new Vector3(
                    (1f + squash * 0.5f) * stretch,
                    (1f - squash) * (1f - bob * 0.4f),
                    1f);
                _visual.localRotation = Quaternion.Euler(0f, 0f, lean);
                _visual.localPosition = new Vector3(0f,
                    -0.5f / Mathf.Max(0.01f, parentScale.y) + bob * 0.1f, 0f);
            }
        }

        private Sprite[] SelectFrames(PlayerState state)
        {
            switch (state)
            {
                case PlayerState.Attack:
                    _currentFps = ATTACK_FPS;
                    return _attackFrames != null && _attackFrames.Length > 0 ? _attackFrames : _idleFrames;
                case PlayerState.Cast:
                    _currentFps = SWORDQI_FPS;
                    return _swordQiFrames != null && _swordQiFrames.Length > 0 ? _swordQiFrames : _idleFrames;
                default:
                    break;
            }

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            float speed = body != null ? Mathf.Abs(body.velocity.x) : 0f;

            if (speed > _moveThreshold)
            {
                _currentFps = RUN_FPS;
                return _runFrames != null && _runFrames.Length > 0 ? _runFrames : _idleFrames;
            }

            _currentFps = IDLE_FPS;
            return _idleFrames;
        }

        private void Apply(Sprite[] frames, bool forceReset)
        {
            if (frames == null || frames.Length == 0 || _renderer == null)
            {
                return;
            }

            if (frames != _currentFrames || forceReset)
            {
                _currentFrames = frames;
                _timer = 0f;
                _index = 0;
            }

            _timer += Time.deltaTime;
            int frame = Mathf.FloorToInt(_timer * _currentFps) % frames.Length;

            if (frame != _index || forceReset)
            {
                _index = frame;
                if (_visualRenderer != null)
                {
                    _visualRenderer.sprite = frames[frame];
                }
            }
        }

        /// <summary>调试/测试：把当前序列重播一遍。</summary>
        public void Restart()
        {
            _timer = 0f;
            _index = -1;
        }

        /// <summary>从完整序列里等距抽取指定帧数（攻击动作用）。</summary>
        private static Sprite[] BuildSubset(Sprite[] source, int count)
        {
            if (source == null || source.Length == 0 || count <= 0 || source.Length <= count)
            {
                return source;
            }

            Sprite[] subset = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                int index = Mathf.RoundToInt((float)i * (source.Length - 1) / (count - 1));
                subset[i] = source[Mathf.Clamp(index, 0, source.Length - 1)];
            }

            return subset;
        }

        private static Sprite[] LoadFrames(string atlasPath)
        {
            Sprite[] loaded = Resources.LoadAll<Sprite>(atlasPath);
            if (loaded == null || loaded.Length == 0)
            {
                return null;
            }

            // 切片名是 atlas_00 / atlas_01…，按名字排序保证播帧顺序
            System.Array.Sort(loaded, delegate (Sprite a, Sprite b)
            {
                return string.CompareOrdinal(a.name, b.name);
            });
            return loaded;
        }
    }
}
