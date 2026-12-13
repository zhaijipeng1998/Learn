using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Player;
using Wuxia.Run;
using Wuxia.Waves;

namespace Wuxia.Core.Diagnostics
{
    /// <summary>
    /// 实拍截图驱动：进 Play 后按时间线摆出几个状态并各截一张，
    /// 用于人工核对画面（尺寸、比例、贴合、可读性），不参与断言。
    /// </summary>
    public sealed class ShotDriver : MonoBehaviour
    {
        private string _dir;

        /// <summary>
        /// Play 启动时自举：编辑器里 new 出来的对象会被场景加载清掉，
        /// 所以改成运行时读标记文件、自己挂上来。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            string flag = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs/shooting.flag");
            if (!File.Exists(flag))
            {
                return;
            }

            File.Delete(flag);
            GameObject host = new GameObject("ShotDriverHost");
            host.AddComponent<ShotDriver>();
            Object.DontDestroyOnLoad(host);
            Debug.Log("[Shot] 截图驱动已自举。");
        }

        private IEnumerator Start()
        {
            _dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs/shots");
            Directory.CreateDirectory(_dir);

            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("01_menu");

            GameRunManager run = FindObjectOfType<GameRunManager>();
            WaveController waves = FindObjectOfType<WaveController>();
            PlayerRigView rig = FindObjectOfType<PlayerRigView>();

            if (run != null)
            {
                run.StartNewRun();
            }

            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("02_idle");

            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("03_wave");

            if (rig != null)
            {
                rig.DebugPlayRun(true);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("04_run");
                rig.DebugPlayRun(false);
            }

            if (rig != null)
            {
                rig.DebugPlayAttack();
                yield return new WaitForSecondsRealtime(0.22f);
                yield return Shot("05_attack");
                yield return new WaitForSecondsRealtime(0.6f);
            }

            if (waves != null)
            {
                waves.SkipToBoss();
                yield return new WaitForSecondsRealtime(1.8f);
                yield return Shot("06_boss");
            }

            yield return new WaitForSecondsRealtime(0.6f);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private IEnumerator Shot(string name)
        {
            string path = Path.Combine(_dir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[Shot] " + path);
            yield return new WaitForEndOfFrame();
        }
    }
}
