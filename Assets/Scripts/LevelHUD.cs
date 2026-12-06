using Gamitech.Juice;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Displays remaining player lives as pixel heart icons in the top-left corner,
/// with heart-break shake + white flash on damage and a pulsing red edge vignette on the last life.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class LevelHUD : MonoBehaviour
{
    [SerializeField] private string levelTitle = "Level 1 - Mati = Jembatan";
    [SerializeField] private PlayerDeath playerDeath;

    private static Texture2D _vignetteTexture;

    private UIDocument _uiDocument;
    private VisualElement _heartsContainer;
    private VisualElement _vignette;
    private VisualElement _criticalHeart;
    private VisualElement _breakingHeart;
    private VisualElement _breakingFlash;

    private float _punchTimer;
    private float _breakTimer;
    private bool _swappedToEmpty;
    private int _lastLives = -1;
    private bool _isCriticalLife;

    private const float PunchDuration = 0.22f;
    private const float BreakDuration = 0.26f;
    private const float BreakSwapDelay = 0.08f;

    public VisualElement Root => _uiDocument != null ? _uiDocument.rootVisualElement : null;
    public string LevelTitle => levelTitle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        _vignetteTexture = null;
    }

    private void Awake()
    {
        _uiDocument = GetComponent<UIDocument>();
    }

    private void OnEnable()
    {
        if (playerDeath == null)
        {
            playerDeath = FindAnyObjectByType<PlayerDeath>();
        }

        CacheElements();

        if (playerDeath != null)
        {
            playerDeath.LivesChanged += UpdateLives;
            UpdateLives(playerDeath.RemainingLives, playerDeath.MaxLives);
        }
    }

    private void Start()
    {
        JuiceVFX.EnsureAmbientDust();

        if (playerDeath == null)
        {
            playerDeath = FindAnyObjectByType<PlayerDeath>();
        }

        if (playerDeath != null)
        {
            UpdateLives(playerDeath.RemainingLives, playerDeath.MaxLives);
        }
    }

    private void OnDisable()
    {
        if (playerDeath != null)
        {
            playerDeath.LivesChanged -= UpdateLives;
        }
    }

    private void Update()
    {
        if (_punchTimer > 0f && _heartsContainer != null)
        {
            _punchTimer = Mathf.Max(0f, _punchTimer - Time.unscaledDeltaTime);
            float t = 1f - (_punchTimer / PunchDuration);
            float scale = Mathf.Lerp(1.24f, 1.0f, t);
            _heartsContainer.style.scale = new StyleScale(new Scale(new Vector2(scale, scale)));
        }

        UpdateHeartBreakAnimation();
        UpdateCriticalEffects();
    }

    private void UpdateHeartBreakAnimation()
    {
        if (_breakTimer <= 0f || _breakingHeart == null)
        {
            return;
        }

        _breakTimer = Mathf.Max(0f, _breakTimer - Time.unscaledDeltaTime);
        float elapsed = BreakDuration - _breakTimer;
        float progress = Mathf.Clamp01(elapsed / BreakDuration);

        // Horizontal shake decaying over BreakDuration
        float shakeAmp = Mathf.Lerp(7f, 0f, progress);
        float shakeX = Mathf.Sin(elapsed * 75f) * shakeAmp;
        _breakingHeart.style.translate = new StyleTranslate(new Translate(shakeX, 0f));

        // Flash white briefly before swapping sprite to Heart_Empty
        if (!_swappedToEmpty && elapsed >= BreakSwapDelay)
        {
            _swappedToEmpty = true;
            _breakingHeart.EnableInClassList("hud-heart--full", false);
            _breakingHeart.EnableInClassList("hud-heart--empty", true);
        }

        if (_breakingFlash != null)
        {
            float flashAlpha = elapsed < BreakSwapDelay
                ? 0.85f
                : Mathf.Lerp(0.85f, 0f, (elapsed - BreakSwapDelay) / (BreakDuration - BreakSwapDelay));
            _breakingFlash.style.opacity = flashAlpha;
        }

        if (_breakTimer <= 0f)
        {
            _breakingHeart.style.translate = StyleKeyword.Null;
            if (_breakingFlash != null)
            {
                _breakingFlash.style.opacity = 0f;
            }
            _breakingHeart = null;
            _breakingFlash = null;
        }
    }

    private void UpdateCriticalEffects()
    {
        if (_isCriticalLife)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 5.2f) + 1f) * 0.5f;

            if (_criticalHeart != null)
            {
                float heartScale = Mathf.Lerp(0.96f, 1.12f, pulse);
                _criticalHeart.style.scale = new StyleScale(new Scale(new Vector2(heartScale, heartScale)));
            }

            if (_vignette != null)
            {
                _vignette.style.opacity = Mathf.Lerp(0.14f, 0.42f, pulse);
            }
        }
        else if (_vignette != null && _vignette.resolvedStyle.opacity > 0.001f)
        {
            _vignette.style.opacity = 0f;
        }
    }

    private void CacheElements()
    {
        VisualElement root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
        if (root == null)
        {
            return;
        }

        _heartsContainer = root.Q<VisualElement>("hearts-container");
        _vignette = root.Q<VisualElement>("critical-vignette");

        if (_vignette != null)
        {
            _vignette.style.backgroundImage = new StyleBackground(GetOrCreateVignetteTexture());
            _vignette.style.opacity = 0f;
        }
    }

    private void UpdateLives(int remaining, int max)
    {
        if (_heartsContainer != null)
        {
            while (_heartsContainer.childCount < max)
            {
                var heart = new VisualElement();
                heart.pickingMode = PickingMode.Ignore;
                heart.AddToClassList("hud-heart");

                var flash = new VisualElement();
                flash.pickingMode = PickingMode.Ignore;
                flash.AddToClassList("hud-heart-flash");
                heart.Add(flash);

                _heartsContainer.Add(heart);
            }

            while (_heartsContainer.childCount > max)
            {
                _heartsContainer.RemoveAt(_heartsContainer.childCount - 1);
            }

            bool tookDamage = _lastLives >= 0 && remaining < _lastLives;

            for (int i = 0; i < max; i++)
            {
                VisualElement heart = _heartsContainer[i];
                VisualElement flash = EnsureFlashChild(heart);

                bool isFull = i < remaining;
                bool isNewlyLost = tookDamage && i == remaining;

                if (isNewlyLost)
                {
                    // Hold full heart momentarily for flash + shake before swapping to empty
                    heart.EnableInClassList("hud-heart--full", true);
                    heart.EnableInClassList("hud-heart--empty", false);
                    _breakingHeart = heart;
                    _breakingFlash = flash;
                    _breakTimer = BreakDuration;
                    _swappedToEmpty = false;
                }
                else
                {
                    heart.EnableInClassList("hud-heart--full", isFull);
                    heart.EnableInClassList("hud-heart--empty", !isFull);
                    heart.style.translate = StyleKeyword.Null;
                    if (flash != null) flash.style.opacity = 0f;
                }

                heart.style.scale = StyleKeyword.Null;
            }

            _criticalHeart = remaining == 1 && _heartsContainer.childCount > 0 ? _heartsContainer[0] : null;

            if (tookDamage)
            {
                _punchTimer = PunchDuration;
                _heartsContainer.style.scale = new StyleScale(new Scale(new Vector2(1.24f, 1.24f)));
            }
        }

        _isCriticalLife = remaining == 1;
        if (!_isCriticalLife && _vignette != null)
        {
            _vignette.style.opacity = 0f;
        }

        _lastLives = remaining;
    }

    private static VisualElement EnsureFlashChild(VisualElement heart)
    {
        if (heart.childCount > 0)
        {
            return heart[0];
        }

        var flash = new VisualElement();
        flash.pickingMode = PickingMode.Ignore;
        flash.AddToClassList("hud-heart-flash");
        heart.Add(flash);
        return flash;
    }

    private static Texture2D GetOrCreateVignetteTexture()
    {
        if (_vignetteTexture != null)
        {
            return _vignetteTexture;
        }

        const int size = 64;
        _vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float ny = Mathf.Abs((y - half) / half);
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x - half) / half);
                float edge = Mathf.Max(nx, ny);
                float corner = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) * 0.72f);
                float strength = Mathf.SmoothStep(0.62f, 1.0f, Mathf.Max(edge, corner));
                pixels[y * size + x] = new Color(0.92f, 0.14f, 0.18f, strength * 0.75f);
            }
        }

        _vignetteTexture.SetPixels(pixels);
        _vignetteTexture.Apply();
        return _vignetteTexture;
    }
}
