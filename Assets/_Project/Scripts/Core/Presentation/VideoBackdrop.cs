using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 视频背景：把一段 mp4 循环播放铺在角色层的最后面。
    /// 用「Screen Space - Camera 画布 + planeDistance 拉远」实现：
    /// 屏幕空间覆盖画布会永远盖在精灵之上，所以必须走相机空间才能待在角色后面。
    /// 视频从 Resources/GameBackground 读取，不需要在场景里拖引用。
    /// @trace ART-002
    /// </summary>
    public sealed class VideoBackdrop : MonoBehaviour
    {
        private const string CLIP_PATH = "GameBackground";
        private const float PLANE_DISTANCE = 50f;
        private const int SORTING_ORDER = -100;

        [SerializeField] private bool _hideProceduralBackdrop = true;

        private VideoPlayer _player;
        private RenderTexture _target;
        private RawImage _rawImage;

        public bool IsPlaying { get { return _player != null && _player.isPlaying; } }
        public bool HasTexture { get { return _target != null && _rawImage != null && _rawImage.texture != null; } }
        public long Frame { get { return _player != null ? _player.frame : -1; } }

        private void Awake()
        {
#if UNITY_WEBGL
            // 浏览器里 VideoPlayer 依赖用户手势解锁与编解码支持，网页版先不启用视频背景，
            // 让程序化远山/竹影兜底，避免整块黑屏。
            return;
#endif

            VideoClip clip = Resources.Load<VideoClip>(CLIP_PATH);
            if (clip == null)
            {
                Debug.LogWarning("[VideoBackdrop] 找不到 Resources/" + CLIP_PATH + ".mp4，背景视频未启用。");
                return;
            }

            int width = clip.width > 0 ? (int)clip.width : 1920;
            int height = clip.height > 0 ? (int)clip.height : 1080;

            BuildCanvas(clip, width, height);

            if (_hideProceduralBackdrop)
            {
                GameObject procedural = GameObject.Find("Backdrop");
                if (procedural != null)
                {
                    // 先让远景层建好（停用状态下 Awake 不执行，之后想恢复会缺子块），
                    // 再停用：视频里已经有景，两层叠在一起会脏。
                    BackdropView view = procedural.GetComponent<BackdropView>();
                    if (view != null)
                    {
                        view.Build();
                    }

                    procedural.SetActive(false);
                }
            }
        }

        private void BuildCanvas(VideoClip clip, int width, int height)
        {
            _target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            _target.name = "VideoBackdropRT";
            _target.Create();

            GameObject canvasGo = new GameObject("VideoBackdropCanvas");
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = PLANE_DISTANCE;
            canvas.sortingOrder = SORTING_ORDER;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject imageGo = new GameObject("VideoSurface");
            imageGo.transform.SetParent(canvasGo.transform, false);

            _rawImage = imageGo.AddComponent<RawImage>();
            _rawImage.texture = _target;
            _rawImage.raycastTarget = false;
            _rawImage.color = Color.white;

            RectTransform rect = _rawImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // 视频比例与屏幕不一致时按比例缩放，不拉伸变形
            AspectRatioFitter fitter = imageGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)width / Mathf.Max(1, height);

            _player = gameObject.AddComponent<VideoPlayer>();
            _player.clip = clip;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _target;
            _player.isLooping = true;
            _player.playOnAwake = false;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.skipOnDrop = true;
            _player.Play();
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.Stop();
            }

            if (_target != null)
            {
                _target.Release();
                Destroy(_target);
            }
        }
    }
}
