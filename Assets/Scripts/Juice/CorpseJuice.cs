using UnityEngine;

namespace Gamitech.Juice
{
    /// <summary>
    /// Adds a pop-in scale, white flash on spawn, and heavy landing impact feedback for corpses.
    /// </summary>
    public class CorpseJuice : MonoBehaviour
    {
        [SerializeField] private float popDuration = 0.16f;
        [SerializeField] private float flashDuration = 0.14f;
        [SerializeField] private float startScaleMultiplier = 1.24f;
        [SerializeField] private bool heavyImpactFeedback = false;

        private SpriteRenderer _spriteRenderer;
        private Vector3 _targetScale;
        private Color _originalColor;
        private float _popTimer;
        private float _flashTimer;
        private bool _hasLandedOnce;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _targetScale = transform.localScale;
            if (_spriteRenderer != null)
            {
                _originalColor = _spriteRenderer.color;
            }
        }

        private void OnEnable()
        {
            _popTimer = popDuration;
            _flashTimer = flashDuration;
            transform.localScale = _targetScale * startScaleMultiplier;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.white;
            }
        }

        private void Update()
        {
            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - Time.deltaTime);
                float t = popDuration > 0f ? 1f - (_popTimer / popDuration) : 1f;
                transform.localScale = Vector3.Lerp(_targetScale * startScaleMultiplier, _targetScale, t);
            }

            if (_flashTimer > 0f && _spriteRenderer != null)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - Time.deltaTime);
                float t = flashDuration > 0f ? 1f - (_flashTimer / flashDuration) : 1f;
                _spriteRenderer.color = Color.Lerp(Color.white, _originalColor, t);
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

