using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// Windows 桌面版构建：产出可下载试玩的 zip 用。
    /// @trace UI-005
    /// </summary>
    public static class DesktopBuilder
    {
        private const string SCENE = "Assets/_Project/Scenes/MainGame.unity";
        private const string OUTPUT = "Builds/Windows/WuxiaRogue.exe";

        [MenuItem("Tools/武侠肉鸽/构建 Windows 桌面版", false, 51)]
        public static void BuildFromMenu()
        {
            Build();
        }

        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }

            string dir = Path.GetDirectoryName(OUTPUT);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = new[] { SCENE };
            options.locationPathName = OUTPUT;
            options.target = BuildTarget.StandaloneWindows64;
            options.options = BuildOptions.None;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Windows] 构建成功：" + OUTPUT + "，体积 " + (summary.totalSize / 1048576f).ToString("F1") + " MB");
            }
            else
            {
                Debug.LogError("[Windows] 构建失败：" + summary.result + "，错误 " + summary.totalErrors);
            }
        }
    }
}
