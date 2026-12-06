using UnityEngine;

namespace Gamitech.UI
{
    /// <summary>
    /// Animates a modal card or menu stack with an OutBack overshoot pop-in
    /// and triggers staggered button entrances on its child UIButtonJuice components.
    /// </summary>
    public class UICardJuice : MonoBehaviour
    {
        [SerializeField] private bool animateCardScale = true;
        [SerializeField] private float cardDuration = 0.24f;
        [SerializeField] private float startScale = 0.84f;
        [SerializeField] private float buttonInitialDelay = 0.06f;
        [SerializeField] private float buttonStaggerStep = 0.045f;
        [SerializeField] private UIButtonJuice[] extraStaggerButtons;

        private Vector3 _baseScale = Vector3.one;
        private bool _cachedScale;
        private bool _isAnimatingCard;
        private float _cardElapsed;

        private void Awake()
        {
            CacheScale();
        }

        private void OnEnable()
        {
            CacheScale();

            if (animateCardScale && cardDuration > 0f)
            {
                _isAnimatingCard = true;
                _cardElapsed = 0f;
                transform.localScale = _baseScale * startScale;
            }

            TriggerStaggeredButtons();
        }

        private void OnDisable()
        {
            _isAnimatingCard = false;
            if (_cachedScale)
            {
                transform.localScale = _baseScale;
            }
        }

        private void Update()
        {
            if (!_isAnimatingCard)
            {
                return;
            }

            _cardElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_cardElapsed / cardDuration);
            float eased = EaseOutBack(t);
            float s = Mathf.LerpUnclamped(startScale, 1f, eased);
            transform.localScale = _baseScale * s;

            if (t >= 1f)
            {
                _isAnimatingCard = false;
                transform.localScale = _baseScale;
            }
        }

        public void Configure(bool shouldScaleCard, UIButtonJuice[] additionalButtons = null)
        {
            animateCardScale = shouldScaleCard;
            extraStaggerButtons = additionalButtons;
        }

        private void TriggerStaggeredButtons()
        {
            int order = 0;
            UIButtonJuice[] childButtons = GetComponentsInChildren<UIButtonJuice>(false);
            for (int i = 0; i < childButtons.Length; i++)
            {
                UIButtonJuice btn = childButtons[i];
                if (btn != null && btn.IncludeInStagger && btn.gameObject.activeInHierarchy)
                {
                    btn.PlayEntrance(buttonInitialDelay + order * buttonStaggerStep);
                    order++;
                }
            }

            if (extraStaggerButtons != null)
            {
                for (int i = 0; i < extraStaggerButtons.Length; i++)
                {
                    UIButtonJuice btn = extraStaggerButtons[i];
                    if (btn != null && btn.IncludeInStagger && btn.gameObject.activeInHierarchy)
                    {
                        btn.PlayEntrance(buttonInitialDelay + order * buttonStaggerStep);
                        order++;
                    }
                }
            }
        }

        private void CacheScale()
        {
            if (_cachedScale)
            {
                return;
            }

            _baseScale = transform.localScale;
            _cachedScale = true;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}

