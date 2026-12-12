using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 把 Game 视图切到 1920×1080 固定档位。
    /// Game 视图尺寸是编辑器本地偏好、不随工程走，所以这里只能在编辑器内用反射设置：
    /// 反射失败时不阻断流程，只提示手工在 Game 视图下拉里选 1920×1080。
    /// @trace PLAT-001
    /// </summary>
    [InitializeOnLoad]
    public static class GameViewSizeLock
    {
        private const int TARGET_WIDTH = 1920;
        private const int TARGET_HEIGHT = 1080;

        static GameViewSizeLock()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryLock;
        }

        [MenuItem("Tools/武侠肉鸽/锁定 Game 视图 1920×1080", false, 20)]
        public static void TryLock()
        {
            try
            {
                Assembly editorAssembly = typeof(EditorWindow).Assembly;
                Type gameViewType = editorAssembly.GetType("UnityEditor.GameView");
                Type sizesType = editorAssembly.GetType("UnityEditor.GameViewSizes");
                if (gameViewType == null || sizesType == null)
                {
                    ReportManualFallback("GameView 类型解析失败");
                    return;
                }

                object[] windows = Resources.FindObjectsOfTypeAll(gameViewType);
                if (windows == null || windows.Length == 0)
                {
                    Debug.Log("[GameViewSizeLock] 没有打开的 Game 视图，跳过。需要时点菜单 Tools/武侠肉鸽/锁定 Game 视图。");
                    return;
                }

                int index = FindSizeIndex(sizesType);
                if (index < 0)
                {
                    ReportManualFallback("Game 视图列表里没有 1920×1080 档位");
                    return;
                }

                PropertyInfo selectedIndex = gameViewType.GetProperty(
                    "selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (selectedIndex == null)
                {
                    ReportManualFallback("selectedSizeIndex 属性不存在");
                    return;
                }

                for (int i = 0; i < windows.Length; i++)
                {
                    selectedIndex.SetValue(windows[i], index, null);
                    if (windows[i] is EditorWindow)
                    {
                        ((EditorWindow)windows[i]).Repaint();
                    }
                }

                Debug.Log("[GameViewSizeLock] Game 视图已锁定 " + TARGET_WIDTH + "×" + TARGET_HEIGHT + "。");
            }
            catch (Exception exception)
            {
                ReportManualFallback(exception.Message);
            }
        }

        private static int FindSizeIndex(Type sizesType)
        {
            Type singletonType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            PropertyInfo instanceProperty = singletonType.GetProperty(
                "instance",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (instanceProperty == null)
            {
                return -1;
            }

            object sizes = instanceProperty.GetValue(null, null);
            if (sizes == null)
            {
                return -1;
            }

            PropertyInfo currentGroup = sizesType.GetProperty(
                "currentGroup",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (currentGroup == null)
            {
                return -1;
            }

            object group = currentGroup.GetValue(sizes, null);
            if (group == null)
            {
                return -1;
            }

            MethodInfo totalCountMethod = group.GetType().GetMethod("GetTotalCount");
            MethodInfo getSizeMethod = group.GetType().GetMethod("GetGameViewSize");
            if (totalCountMethod == null || getSizeMethod == null)
            {
                return -1;
            }

            int total = (int)totalCountMethod.Invoke(group, null);
            for (int i = 0; i < total; i++)
            {
                object size = getSizeMethod.Invoke(group, new object[] { i });
                if (size == null)
                {
                    continue;
                }

                Type sizeType = size.GetType();
                PropertyInfo width = sizeType.GetProperty("width");
                PropertyInfo height = sizeType.GetProperty("height");
                if (width == null || height == null)
                {
                    continue;
                }

                if ((int)width.GetValue(size, null) == TARGET_WIDTH
                    && (int)height.GetValue(size, null) == TARGET_HEIGHT)
                {
                    return i;
                }
            }

            return -1;
        }

        private static void ReportManualFallback(string reason)
        {
            Debug.LogWarning("[GameViewSizeLock] 自动设置未成功（" + reason
                + "）。手工做法：Game 视图左上角分辨率下拉 → 选 1920×1080 → 勾 Fixed Resolution。");
        }
    }
}
