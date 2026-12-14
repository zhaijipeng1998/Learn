using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// WebGL 构建（在线试玩版）。
    /// 两个必须改的默认值：
    /// 1) 压缩格式必须关掉——GitHub Pages 不会给 .br/.gz 资源加 Content-Encoding 响应头，
    ///    用默认 Brotli 会一直卡在加载界面；
    /// 2) 开 Decompression Fallback 兜底，避免某些静态托管读不出压缩包。
    /// @trace UI-005
    /// </summary>
    public static class WebGLBuilder
    {
        private const string SCENE = "Assets/_Project/Scenes/MainGame.unity";
        private const string OUTPUT = "Builds/WebGL";

        [MenuItem("Tools/武侠肉鸽/构建 WebGL（在线试玩）", false, 50)]
        public static void BuildFromMenu()
        {
            Build();
        }

        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.runInBackground = true;

            if (!Directory.Exists(OUTPUT))
            {
                Directory.CreateDirectory(OUTPUT);
            }

            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = new[] { SCENE };
            options.locationPathName = OUTPUT;
            options.target = BuildTarget.WebGL;
            options.options = BuildOptions.None;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[WebGL] 构建成功：" + OUTPUT + "，体积 " + (summary.totalSize / 1048576f).ToString("F1") + " MB");
            }
            else
            {
                Debug.LogError("[WebGL] 构建失败：" + summary.result + "，错误 " + summary.totalErrors);
            }
        }
    }
}
