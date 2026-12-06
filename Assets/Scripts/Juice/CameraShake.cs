using UnityEngine;

namespace Gamitech.Juice
{
    /// <summary>
    /// Applies damped camera shake using unscaled time so it still runs during hitstop.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        private static CameraShake _instance;

        private Vector3 _baseLocalPosition;
        private bool _hasBasePosition;
        private float _timer;
        private float _duration;
        private float _magnitude;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        private void Awake()
        {
            _instance = this;
            _baseLocalPosition = transform.localPosition;
            _hasBasePosition = true;
        }

        private void OnDisable()
        {
            if (_hasBasePosition)
            {
                transform.localPosition = _baseLocalPosition;
            }
        }

        private void LateUpdate()
        {
            if (_timer <= 0f)
            {
                return;
            }

            _timer -= Time.unscaledDeltaTime;
            if (_timer <= 0f)
            {
                _timer = 0f;
                transform.localPosition = _baseLocalPosition;
                return;
            }

            float progress = _duration > 0f ? (_timer / _duration) : 0f;
            float currentMag = _magnitude * progress;
            Vector2 offset = Random.insideUnitCircle * currentMag;
            transform.localPosition = _baseLocalPosition + new Vector3(offset.x, offset.y, 0f);
        }

        /// <summary>
        /// Triggers a camera shake on the active Main Camera.
        /// </summary>
        public static void Trigger(float duration = 0.14f, float magnitude = 0.12f)
        {
            if (_instance == null || !_instance.gameObject.activeInHierarchy)
            {
                Camera mainCam = Camera.main;
                if (mainCam == null)
                {
                    mainCam = FindAnyObjectByType<Camera>();
                }

                if (mainCam == null)
                {
                    return;
                }

                _instance = mainCam.GetComponent<CameraShake>();
                if (_instance == null)
                {
                    _instance = mainCam.gameObject.AddComponent<CameraShake>();
                }
            }

            _instance.StartShake(duration, magnitude);
        }

        private void StartShake(float duration, float magnitude)
        {
            if (!_hasBasePosition)
            {
                _baseLocalPosition = transform.localPosition;
                _hasBasePosition = true;
            }

            if (duration > _timer || magnitude > _magnitude)
            {
                _duration = Mathf.Max(0.01f, duration);
                _timer = _duration;
                _magnitude = magnitude;
            }
        }
    }
}

