using UnityEngine;
using Wuxia.Core.Presentation;

namespace Wuxia.Player
{
    /// <summary>
    /// 玩家骨骼视图：6 层解剖切片按关节父子关系做 2D 正运动学（FK）。
    /// 每层只绕自己的关节旋转，静止时 6 层叠加与原图逐像素一致（实测还原率 100%）。
    /// 素材：Resources/Art/characters/player/rig（同画布 890x1024、同 PPU）。
    /// @trace ART-005
    /// </summary>
    public sealed class PlayerRigView : MonoBehaviour
    {
        private const string DIR = "Art/characters/player/rig/";

        // 顺序即绘制顺序（后面的盖前面）：腿 → 躯干 → 后臂 → 前臂 → 头 → 武器
        private static readonly string[] FILE =
        {
            "rig_05_legs", "rig_02_torso", "rig_04_arm_back",
            "rig_03_arm_front", "rig_01_head", "rig_06_weapon"
        };

        // 各层旋转轴（画布比例，y 向上）——与 rig.json 的关节一致
        private static readonly Vector2[] PIVOT =
        {
            new Vector2(0.5079f, 0.5488f),   // legs      → 髋
            new Vector2(0.5079f, 0.5488f),   // torso     → 髋
            new Vector2(0.5079f, 0.7246f),   // arm_back  → 后肩
            new Vector2(0.6157f, 0.7441f),   // arm_front → 前肩
            new Vector2(0.5865f, 0.7598f),   // head      → 颈
            new Vector2(0.4753f, 0.4766f)    // weapon    → 握点
        };

        // 父子：-1 为根；arm 与 head 挂在躯干上，武器挂在持剑臂上
        private static readonly int[] PARENT = { -1, -1, 1, 1, 1, 2 };

        // 挥砍的力度交给「整体前俯 + 前冲 + 刀光」：这把剑长约两倍身高，
        // 纯手臂旋转超过 30° 必然把剑甩穿身体（实测 45°/60° 都会穿过躯干）。
        private static readonly float[] ATTACK_ARM = { 0f, 10f, 18f, 15f, -6f, -14f, -8f, 0f };
        private static readonly float[] ATTACK_TORSO = { 0f, -1f, -2f, -1f, 2f, 3f, 2f, 0f };
        private static readonly float[] ATTACK_LEGS = { 0f, 1f, 2f, 1f, -1f, -1f, 0f, 0f };
        // 整体：绕脚底前俯后仰 + 前冲位移
        private static readonly float[] ATTACK_ROOT_ANGLE = { 0f, -8f, -14f, -8f, 6f, 11f, 6f, 0f };
        private static readonly float[] ATTACK_ROOT_ADVANCE = { 0f, 0.03f, 0.09f, 0.15f, 0.18f, 0.10f, 0.03f, 0f };
        private const float ATTACK_FRAME = 0.05f;   // 8 帧 × 50 ms = 0.40 s

        [SerializeField] private PlayerController _controller;
        [SerializeField] private bool _useRig = true;

        private SpriteRenderer _slash;
        private Transform _root;
        private Vector3 _rootHome;
        private Transform[] _nodes;
        private SpriteRenderer[] _renderers;
        private float[] _angle;
        private Vector2 _canvas = Vector2.one;
        private float _t;
        private float _attackTime = -1f;
        private bool _ready;
        // 截图/调试用：强制进入某个动作分支（不改玩家真实状态，只让画面摆出该姿势）
        private bool _forceRun;
        private bool _forceAttack;

        public bool IsReady { get { return _ready; } }

        /// <summary>截图/调试：强制播一次奔跑姿态。</summary>
        public void DebugPlayRun(bool on)
        {
            _forceRun = on;
            if (on)
            {
                _forceAttack = false;
                _attackTime = -1f;
            }
        }

        /// <summary>截图/调试：强制播一次攻击动作（含刀光）。</summary>
        public void DebugPlayAttack()
        {
            _forceAttack = true;
            _forceRun = false;
            _attackTime = 0f;
        }
        public int LayerCount { get { return _ready ? _nodes.Length : 0; } }
        public Vector2 CanvasSize { get { return _canvas; } }
        public float[] Angles { get { return _angle; } }

        private void Awake()
        {
            if (_controller == null)
            {
                _controller = GetComponent<PlayerController>();
            }
        }

        private void Start()
        {
            if (_useRig)
            {
                Build();
            }
        }

        public void Build()
        {
            if (_ready)
            {
                return;
            }

            Sprite[] sprites = new Sprite[FILE.Length];
            for (int i = 0; i < FILE.Length; i++)
            {
                sprites[i] = Resources.Load<Sprite>(DIR + FILE[i]);
                if (sprites[i] == null)
                {
                    Debug.LogWarning("[Rig] 缺少分层切片 " + DIR + FILE[i] + "，回退到立绘视图。");
                    return;
                }
            }

            _canvas = sprites[0].bounds.size;

            GameObject rootGo = new GameObject("Rig");
            rootGo.transform.SetParent(transform, false);
            // 视觉根落在实体下沿：碰撞体是 1×1，半高即 0.5
            rootGo.transform.localPosition = new Vector3(0f, -0.5f, 0f);

            // 抵消父级的非等比缩放：
            // 实体 localScale 是 (0.85, 2.0)，视觉子节点若直接继承，纵向被拉长 2.35 倍，
            // 人就会又瘦又高。改为按碰撞体的世界高度做「等比」缩放，横纵同一倍率。
            float worldHeight = Mathf.Abs(transform.localScale.y);
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                worldHeight = box.size.y * Mathf.Abs(transform.localScale.y);
            }

            float worldScale = worldHeight / Mathf.Max(0.001f, _canvas.y);
            Vector3 parentScale = transform.localScale;
            rootGo.transform.localScale = new Vector3(
                worldScale / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)),
                worldScale / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)),
                1f);

            _root = rootGo.transform;
            _rootHome = _root.localPosition;

            _nodes = new Transform[FILE.Length];
            _renderers = new SpriteRenderer[FILE.Length];
            _angle = new float[FILE.Length];

            for (int i = 0; i < FILE.Length; i++)
            {
                GameObject go = new GameObject(FILE[i]);
                go.transform.SetParent(rootGo.transform, false);

                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprites[i];
                renderer.color = Color.white;
                renderer.sortingOrder = 20 + i;

                // 纸白描边：同贴图放大 3% 垫在本体之下，形成一圈浅色轮廓。
                // 没有它主角和敌人都是同一种墨黑剪影，玩家分不清哪个是自己。
                GameObject outlineGo = new GameObject("outline");
                outlineGo.transform.SetParent(go.transform, false);
                outlineGo.transform.localScale = new Vector3(1.08f, 1.08f, 1f);
                SpriteRenderer outline = outlineGo.AddComponent<SpriteRenderer>();
                outline.sprite = sprites[i];
                outline.color = new Color(1f, 0.99f, 0.96f, 0.92f);
                outline.sortingOrder = 19;

                _nodes[i] = go.transform;
                _renderers[i] = renderer;
            }

            BuildSlash(rootGo.transform);
            ApplyFk();

            // 接管显示：停用立绘视图与根渲染器，避免两层画面叠加
            PlayerArtView art = GetComponent<PlayerArtView>();
            if (art != null)
            {
                art.enabled = false;
            }

            Transform visual = transform.Find("Visual");
            if (visual != null)
            {
                visual.gameObject.SetActive(false);
            }

            SpriteRenderer rootRenderer = GetComponent<SpriteRenderer>();
            if (rootRenderer != null)
            {
                rootRenderer.enabled = false;
            }

            _ready = true;
            Debug.Log("[Rig] 玩家骨骼视图就绪：" + FILE.Length + " 层，画布 "
                + _canvas.x.ToString("F3") + " x " + _canvas.y.ToString("F3"));
        }

        private void Update()
        {
            if (!_ready)
            {
                return;
            }

            float dt = Time.deltaTime;
            _t += dt;

            PlayerState state = _controller != null ? _controller.State : PlayerState.Idle;
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            float speed = body != null ? Mathf.Abs(body.velocity.x) : 0f;

            if (state == PlayerState.Attack || _forceAttack)
            {
                if (_attackTime < 0f)
                {
                    _attackTime = 0f;
                }
            }
            else
            {
                _attackTime = -1f;
            }

            // 强制攻击播完一轮就自动放开，避免卡在攻击姿势
            if (_forceAttack && _attackTime > 0.46f)
            {
                _forceAttack = false;
                _attackTime = -1f;
            }

            if (_attackTime >= 0f)
            {
                // 攻击优先：不能被跑动/施法覆盖
                TickAttack(dt);
                TickSlash();
            }
            else
            {
                if (_slash != null)
                {
                    _slash.enabled = false;
                }

                ResetRootMotion();

                if (state == PlayerState.Cast)
                {
                    TickCast();
                }
                else if (speed > 0.15f || _forceRun)
                {
                    TickRun();
                }
                else
                {
                    TickIdle();
                }
            }

            ApplyFk();
        }

        /// <summary>
        /// 攻击刀光：手臂只能小幅摆动，挥砍的"力度"靠这道弧光交代，
        /// 否则玩家看不出打出去了。
        /// </summary>
        private void BuildSlash(Transform root)
        {
            GameObject go = new GameObject("Slash");
            go.transform.SetParent(root, false);
            _slash = go.AddComponent<SpriteRenderer>();
            _slash.sprite = SilhouetteArt.Get(SilhouetteKind.BladeQi);
            _slash.color = new Color(0.98f, 0.96f, 0.92f, 0.95f);
            _slash.sortingOrder = 40;
            _slash.enabled = false;
        }

        private void TickSlash()
        {
            if (_slash == null)
            {
                return;
            }

            bool visible = _attackTime >= 0.16f && _attackTime <= 0.30f;
            _slash.enabled = visible;

            if (!visible)
            {
                return;
            }

            float k = Mathf.InverseLerp(0.16f, 0.30f, _attackTime);
            _slash.transform.localPosition = new Vector3(
                0.13f + 0.13f * k, 0.04f - 0.07f * k, 0f);
            _slash.transform.localRotation = Quaternion.Euler(0f, 0f, -50f + 65f * k);
            _slash.transform.localScale = new Vector3(
                0.42f + 0.18f * k, 0.42f + 0.18f * k, 1f);
        }

        /// <summary>2D 正运动学：逐层叠加父级旋转，绕各自关节转。</summary>
        private void ApplyFk()
        {
            float[] accAngle = new float[_nodes.Length];
            Vector2[] accPos = new Vector2[_nodes.Length];
            float cx = _canvas.x;
            float cy = _canvas.y;
            float halfCy = cy * 0.5f;

            for (int i = 0; i < _nodes.Length; i++)
            {
                int parent = PARENT[i];
                float parentAngle = parent >= 0 ? accAngle[parent] : 0f;
                Vector2 parentPos = parent >= 0 ? accPos[parent] : Vector2.zero;

                // 关节在画布坐标系中的位置（原点为画布中心）
                Vector2 pivot = new Vector2((PIVOT[i].x - 0.5f) * cx, (PIVOT[i].y - 0.5f) * cy);

                // 绕 pivot 旋转时，画布中心的位移必须满足 pivot 不动
                Vector2 self = pivot - Rotate(pivot, _angle[i]);

                accPos[i] = parentPos + Rotate(self, parentAngle);
                accAngle[i] = parentAngle + _angle[i];

                _nodes[i].localPosition = new Vector3(accPos[i].x, accPos[i].y + halfCy, 0f);
                _nodes[i].localRotation = Quaternion.Euler(0f, 0f, accAngle[i]);
            }
        }

        private void TickIdle()
        {
            float p = _t * 1.8f;
            _angle[0] = 0.3f * Mathf.Sin(p);                        // 腿
            _angle[1] = 1.0f * Mathf.Sin(p);                        // 躯干呼吸
            _angle[2] = 0.9f * Mathf.Sin(p + 1.3f);                 // 持剑臂
            _angle[3] = 1.6f * Mathf.Sin(p + 0.9f);                 // 前臂
            _angle[4] = -0.8f * Mathf.Sin(p + 0.5f);                // 头
            _angle[5] = 0f;
        }

        private void TickRun()
        {
            float p = _t * 9f;
            ApplyRootMotion(2.5f + 1.0f * Mathf.Sin(p * 2f), 0f);
            _angle[0] = 12f * Mathf.Sin(p) + 2f;                    // 腿摆动（与躯干重叠 58px）
            _angle[1] = 3f + 1.2f * Mathf.Sin(p * 2f);              // 躯干前倾
            _angle[2] = -5f * Mathf.Sin(p);                         // 持剑臂反向摆
            _angle[3] = 5f * Mathf.Sin(p + Mathf.PI);               // 前臂反相
            _angle[4] = -2f;                                        // 头稳定
            _angle[5] = 0f;
        }

        private void TickCast()
        {
            _angle[0] = 0f;
            _angle[1] = -3f;
            _angle[2] = -4f;
            _angle[3] = 24f;                                        // 前臂抬起画符
            _angle[4] = 2f;
            _angle[5] = 0f;
        }

        private void TickAttack(float dt)
        {
            _attackTime += dt;
            float frame = _attackTime / ATTACK_FRAME;
            int index = Mathf.FloorToInt(frame);
            float frac = frame - index;

            int a = Mathf.Clamp(index, 0, ATTACK_ARM.Length - 1);
            int b = Mathf.Clamp(index + 1, 0, ATTACK_ARM.Length - 1);

            _angle[2] = Mathf.Lerp(ATTACK_ARM[a], ATTACK_ARM[b], frac);
            _angle[1] = Mathf.Lerp(ATTACK_TORSO[a], ATTACK_TORSO[b], frac);
            _angle[0] = Mathf.Lerp(ATTACK_LEGS[a], ATTACK_LEGS[b], frac);
            _angle[3] = _angle[2] * 0.35f;
            _angle[4] = _angle[1] * 0.5f;
            _angle[5] = 0f;

            ApplyRootMotion(Mathf.Lerp(ATTACK_ROOT_ANGLE[a], ATTACK_ROOT_ANGLE[b], frac),
                Mathf.Lerp(ATTACK_ROOT_ADVANCE[a], ATTACK_ROOT_ADVANCE[b], frac));
        }

        /// <summary>整体动作：绕脚底前俯、沿朝向前冲。剑长，靠整体位移交代力度。</summary>
        private void ApplyRootMotion(float angle, float advanceX)
        {
            if (_root == null)
            {
                return;
            }

            _root.localRotation = Quaternion.Euler(0f, 0f, angle);
            _root.localPosition = _rootHome + new Vector3(advanceX, 0f, 0f);
        }

        private void ResetRootMotion()
        {
            if (_root == null)
            {
                return;
            }

            _root.localRotation = Quaternion.identity;
            _root.localPosition = _rootHome;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
