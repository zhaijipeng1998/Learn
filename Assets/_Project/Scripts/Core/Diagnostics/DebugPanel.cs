using System.Collections.Generic;
using UnityEngine;
using Wuxia.Input;

namespace Wuxia.Core.Diagnostics
{
    /// <summary>
    /// 全局调试面板：F1 开关，列 FPS / 时间缩放，再把各模块注册的分区画出来。
    /// 数值改动只落在运行时对象上，停止 Play 即复位。
    /// 【架构例外】本文件是 Core 唯一引用 Input 模块的位置，仅用于开发期开关；
    /// 发布构建可整体剔除本目录，运行时依赖方向不受影响。
    /// @trace UI-001
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DebugPanel : MonoBehaviour
    {
        private const int WINDOW_ID = 0x5A17;

        [SerializeField] private InputReader _input;
        [SerializeField] private MonoBehaviour[] _sourceBehaviours;
        [SerializeField] private bool _isVisibleOnStart = false;

        private readonly List<IDebugPanelSource> _sources = new List<IDebugPanelSource>();
        private bool _isVisible;
        private Rect _windowRect = new Rect(16f, 16f, 380f, 560f);
        private Vector2 _scroll;
        private float _smoothFps = 60f;

        private void Awake()
        {
            _isVisible = _isVisibleOnStart;
            if (_sourceBehaviours == null)
            {
                return;
            }

            for (int i = 0; i < _sourceBehaviours.Length; i++)
            {
                MonoBehaviour behaviour = _sourceBehaviours[i];
                if (behaviour == null)
                {
                    continue;
                }

                IDebugPanelSource source = behaviour as IDebugPanelSource;
                if (source != null)
                {
                    _sources.Add(source);
                }
                else
                {
                    Debug.LogWarning("[DebugPanel] " + behaviour.name + " 没实现 IDebugPanelSource，已跳过。");
                }
            }
        }

        private void Update()
        {
            float frameSeconds = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            _smoothFps = Mathf.Lerp(_smoothFps, 1f / frameSeconds, 0.1f);

            if (_input != null && _input.IsDebugTogglePressed)
            {
                _isVisible = !_isVisible;
            }
        }

        private void OnGUI()
        {
            if (!_isVisible)
            {
                return;
            }

            GUI.depth = 0;
            _windowRect = GUI.Window(WINDOW_ID, _windowRect, DrawWindow, "调试面板 · F1 开关");
        }

        private void DrawWindow(int windowId)
        {
            GUILayout.BeginVertical();

            GUILayout.Label("FPS  " + Mathf.RoundToInt(_smoothFps) + "   帧时 " + (1000f / Mathf.Max(0.01f, _smoothFps)).ToString("F2") + " ms");
            GUILayout.Label("时间缩放 " + Time.timeScale.ToString("F2")
                + (Time.timeScale < 0.99f ? "  ← 被改动过，拖回 1.00 才正常" : string.Empty));

            // 下限 0.2：不小心点到滑条最左会把整个游戏停住，排查起来极难
            float timeScale = GUILayout.HorizontalSlider(Time.timeScale, 0.2f, 2f);
            if (!Mathf.Approximately(timeScale, Time.timeScale))
            {
                Time.timeScale = Mathf.Clamp(Mathf.Round(timeScale * 20f) / 20f, 0.2f, 2f);
            }

            GUILayout.Space(4f);
            _scroll = GUILayout.BeginScrollView(_scroll);

            if (_sources.Count == 0)
            {
                GUILayout.Label("没有可调分区。检查 DebugPanel 的 Sources 是否挂上了模块。");
            }

            for (int i = 0; i < _sources.Count; i++)
            {
                IDebugPanelSource source = _sources[i];
                GUILayout.Space(6f);
                GUILayout.Label("— " + source.DebugSectionTitle + " —");
                source.DrawDebugSection();
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width, 22f));
        }
    }
}
