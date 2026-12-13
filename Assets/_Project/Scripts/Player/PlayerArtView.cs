using UnityEngine;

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

            _idleFrames = LoadFrames(IDLE_ATLAS);
            _runFrames = LoadFrames(RUN_ATLAS);
            _attackFrames = BuildSubset(LoadFrames(ATTACK_ATLAS), ATTACK_FRAME_COUNT);
            _swordQiFrames = LoadFrames(SWORDQI_ATLAS);
        }

        private void Start()
        {
            // 所有 Awake 跑完后再定初始画面，避免被别的组件覆盖
            if (_renderer != null)
            {
                _renderer.color = Color.white;
            }

            Apply(SelectFrames(_controller != null ? _controller.State : PlayerState.Idle), true);
        }

        private void Update()
        {
            if (HasClips)
            {
                Apply(SelectFrames(_controller != null ? _controller.State : PlayerState.Idle), false);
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
                _renderer.sprite = frames[frame];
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
