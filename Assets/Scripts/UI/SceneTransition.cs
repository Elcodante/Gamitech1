using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gamitech.UI
{
    /// <summary>
    /// Persistent singleton screen-fade overlay for smooth transitions between scenes and restarts.
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        private static SceneTransition _instance;

        private UnityEngine.UI.Image _fadeImage;
        private Coroutine _transitionCoroutine;
        private bool _isFading;

        public static bool IsFading => _instance != null && _instance._isFading;

        public static SceneTransition Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<SceneTransition>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("SceneTransition");
                        _instance = go.AddComponent<SceneTransition>();
                    }
                }

                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            SetupOverlayCanvas();
        }

        /// <summary>
        /// Smoothly fades out, loads the target scene by name, and fades back in.
        /// </summary>
        public static void LoadScene(string sceneName, float fadeDuration = 0.22f)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            Instance.StartTransition(() => SceneManager.LoadScene(sceneName), fadeDuration);
        }

        /// <summary>
        /// Smoothly fades out, loads the target scene by build index, and fades back in.
        /// </summary>
        public static void LoadScene(int buildIndex, float fadeDuration = 0.22f)
        {
            Instance.StartTransition(() => SceneManager.LoadScene(buildIndex), fadeDuration);
        }

        private void StartTransition(System.Action loadAction, float fadeDuration)
        {
            if (_isFading)
            {
                return;
            }

            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
            }

            _transitionCoroutine = StartCoroutine(TransitionRoutine(loadAction, Mathf.Max(0.05f, fadeDuration)));
        }

        private IEnumerator TransitionRoutine(System.Action loadAction, float duration)
        {
            _isFading = true;
            Time.timeScale = 1f;
            if (_fadeImage != null)
            {
                _fadeImage.raycastTarget = true;
            }

            yield return FadeRoutine(0f, 1f, duration);
            loadAction?.Invoke();
            yield return null;
            yield return FadeRoutine(1f, 0f, duration);

            if (_fadeImage != null)
            {
                _fadeImage.raycastTarget = false;
            }

            _isFading = false;
            _transitionCoroutine = null;
        }

        private IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float duration)
        {
            if (_fadeImage == null)
            {
                yield break;
            }

            float elapsed = 0f;
            Color c = _fadeImage.color;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / duration));
                _fadeImage.color = c;
                yield return null;
            }

            c.a = toAlpha;
            _fadeImage.color = c;
        }

        private void SetupOverlayCanvas()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            GameObject imgGo = new GameObject("FadeOverlay", typeof(RectTransform));
            imgGo.transform.SetParent(transform, false);
            RectTransform rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _fadeImage = imgGo.AddComponent<UnityEngine.UI.Image>();
            _fadeImage.color = new Color(0.04f, 0.06f, 0.10f, 0f);
            _fadeImage.raycastTarget = false;
        }
    }
}

