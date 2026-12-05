using UnityEngine;

namespace Gamitech.Juice
{
    /// <summary>
    /// Adds a pop-in scale and heavy landing impact feedback for corpses without altering sprite color.
    /// </summary>
    public class CorpseJuice : MonoBehaviour
    {
        [SerializeField] private float popDuration = 0.16f;
        [SerializeField] private float startScaleMultiplier = 1.24f;
        [SerializeField] private bool heavyImpactFeedback = false;

        private Vector3 _targetScale;
        private float _popTimer;
        private bool _hasLandedOnce;

        private void Awake()
        {
            _targetScale = transform.localScale;
        }

        private void OnEnable()
        {
            _popTimer = popDuration;
            transform.localScale = _targetScale * startScaleMultiplier;
        }

        private void Update()
        {
            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - Time.deltaTime);
                float t = popDuration > 0f ? 1f - (_popTimer / popDuration) : 1f;
                transform.localScale = Vector3.Lerp(_targetScale * startScaleMultiplier, _targetScale, t);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!heavyImpactFeedback || _hasLandedOnce)
            {
                return;
            }

            if (collision.relativeVelocity.y > 2.2f)
            {
                _hasLandedOnce = true;
                CameraShake.Trigger(0.10f, 0.08f);
                Vector3 feetPos = new Vector3(transform.position.x, transform.position.y - 0.45f, 0f);
                JuiceVFX.SpawnDust(feetPos, 6, 2.0f, 0.14f);
            }
        }
    }
}
