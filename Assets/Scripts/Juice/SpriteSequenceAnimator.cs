using UnityEngine;

namespace Gamitech.Juice
{
    /// <summary>
    /// Plays a non-looping sprite sequence forward when activated and in reverse when deactivated,
    /// resting on frame 0 when idle and on the final frame when active.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteSequenceAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float frameRate = 18f;

        private SpriteRenderer _spriteRenderer;
        private int _currentFrame;
        private int _targetFrame;
        private float _frameTimer;
        private bool _isPlaying;

        public int CurrentFrame => _currentFrame;
        public int FrameCount => frames != null ? frames.Length : 0;
        public bool IsPlaying => _isPlaying;
        public Sprite CurrentSprite => _spriteRenderer != null ? _spriteRenderer.sprite : null;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyFrame(0);
        }

        private void Update()
        {
            if (!_isPlaying || frames == null || frames.Length == 0 || frameRate <= 0f)
            {
                return;
            }

            _frameTimer += Time.deltaTime;
            float frameDuration = 1f / frameRate;

            while (_frameTimer >= frameDuration && _isPlaying)
            {
                _frameTimer -= frameDuration;

                if (_currentFrame < _targetFrame)
                {
                    _currentFrame++;
                }
                else if (_currentFrame > _targetFrame)
                {
                    _currentFrame--;
                }

                ApplyFrame(_currentFrame);

                if (_currentFrame == _targetFrame)
                {
                    _isPlaying = false;
                }
            }
        }

        /// <summary>
        /// Sets the sequence target (active -> last frame, inactive -> frame 0).
        /// </summary>
        public void SetActivated(bool active, bool immediate = false)
        {
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            _targetFrame = active ? frames.Length - 1 : 0;

            if (immediate)
            {
                _currentFrame = _targetFrame;
                _isPlaying = false;
                _frameTimer = 0f;
                ApplyFrame(_currentFrame);
                return;
            }

            if (_currentFrame == _targetFrame)
            {
                _isPlaying = false;
                return;
            }

            _isPlaying = true;
            _frameTimer = 0f;
        }

        /// <summary>
        /// Advances the sequence manually by deltaTime (useful for deterministic testing).
        /// </summary>
        public void StepSimulation(float deltaTime)
        {
            if (!_isPlaying || frames == null || frames.Length == 0 || frameRate <= 0f)
            {
                return;
            }

            _frameTimer += deltaTime;
            float frameDuration = 1f / frameRate;

            while (_frameTimer >= frameDuration && _isPlaying)
            {
                _frameTimer -= frameDuration;
                if (_currentFrame < _targetFrame) _currentFrame++;
                else if (_currentFrame > _targetFrame) _currentFrame--;

                ApplyFrame(_currentFrame);

                if (_currentFrame == _targetFrame)
                {
                    _isPlaying = false;
                }
            }
        }

        private void ApplyFrame(int index)
        {
            if (_spriteRenderer == null || frames == null || frames.Length == 0)
            {
                return;
            }

            int clamped = Mathf.Clamp(index, 0, frames.Length - 1);
            if (frames[clamped] != null)
            {
                _spriteRenderer.sprite = frames[clamped];
            }
        }
    }
}

