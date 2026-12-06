using UnityEngine;

namespace Gamitech.UI
{
    /// <summary>
    /// Applies a gentle floating and breathing motion to UI elements (such as GameLogo)
    /// using unscaled time.
    /// </summary>
    public class UIFloatJuice : MonoBehaviour
    {
        [SerializeField] private float floatAmplitude = 7f;
        [SerializeField] private float floatFrequency = 1.6f;
        [SerializeField] private float breatheScaleAmplitude = 0.02f;
        [SerializeField] private float breatheFrequency = 1.1f;

        private RectTransform _rt;
        private Vector2 _baseAnchoredPos;
        private Vector3 _baseScale = Vector3.one;
        private bool _cached;

        private void Awake()
        {
            CacheBase();
        }

        private void OnEnable()
        {
            CacheBase();
        }

        private void OnDisable()
        {
            if (_cached)
            {
                if (_rt != null) _rt.anchoredPosition = _baseAnchoredPos;
                transform.localScale = _baseScale;
            }
        }

        private void Update()
        {
            CacheBase();
            float t = Time.unscaledTime;

            if (_rt != null && floatAmplitude > 0f)
            {
                float offsetY = Mathf.Sin(t * floatFrequency) * floatAmplitude;
                _rt.anchoredPosition = new Vector2(_baseAnchoredPos.x, _baseAnchoredPos.y + offsetY);
            }

            if (breatheScaleAmplitude > 0f)
            {
                float s = 1f + Mathf.Sin(t * breatheFrequency) * breatheScaleAmplitude;
                transform.localScale = _baseScale * s;
            }
        }

        private void CacheBase()
        {
            if (_cached)
            {
                return;
            }

            _rt = GetComponent<RectTransform>();
            if (_rt != null)
            {
                _baseAnchoredPos = _rt.anchoredPosition;
            }

            _baseScale = transform.localScale;
            _cached = true;
        }
    }
}

