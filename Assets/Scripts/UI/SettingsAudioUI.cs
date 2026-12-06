using Gamitech.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gamitech.UI
{
    /// <summary>
    /// Binds Main, BGM, and SFX controls (sliders, optional +/- buttons, and stepped bar sprites)
    /// in Settings and Pause panels to AudioManager.Instance.
    /// </summary>
    public class SettingsAudioUI : MonoBehaviour
    {
        [Header("Volume Sliders")]
        [SerializeField] private UnityEngine.UI.Slider mainSlider;
        [SerializeField] private UnityEngine.UI.Slider bgmSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;

        [Header("Optional +/- Buttons")]
        [SerializeField] private UnityEngine.UI.Button mainMinusButton;
        [SerializeField] private UnityEngine.UI.Button mainPlusButton;
        [SerializeField] private UnityEngine.UI.Button bgmMinusButton;
        [SerializeField] private UnityEngine.UI.Button bgmPlusButton;
        [SerializeField] private UnityEngine.UI.Button sfxMinusButton;
        [SerializeField] private UnityEngine.UI.Button sfxPlusButton;

        [Header("Optional Stepped Bar Sprites")]
        [SerializeField] private UnityEngine.UI.Image mainBarImage;
        [SerializeField] private UnityEngine.UI.Image bgmBarImage;
        [SerializeField] private UnityEngine.UI.Image sfxBarImage;
        [SerializeField] private Sprite[] sliderBarSprites;

        [Header("Optional Percentage Labels")]
        [SerializeField] private TMPro.TextMeshProUGUI mainValueText;
        [SerializeField] private TMPro.TextMeshProUGUI bgmValueText;
        [SerializeField] private TMPro.TextMeshProUGUI sfxValueText;

        private void OnEnable()
        {
            SyncSlidersFromAudioManager();

            if (mainSlider != null) mainSlider.onValueChanged.AddListener(OnMainChanged);
            if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(OnBgmChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);

            if (mainMinusButton != null) mainMinusButton.onClick.AddListener(OnMainMinus);
            if (mainPlusButton != null) mainPlusButton.onClick.AddListener(OnMainPlus);
            if (bgmMinusButton != null) bgmMinusButton.onClick.AddListener(OnBgmMinus);
            if (bgmPlusButton != null) bgmPlusButton.onClick.AddListener(OnBgmPlus);
            if (sfxMinusButton != null) sfxMinusButton.onClick.AddListener(OnSfxMinus);
            if (sfxPlusButton != null) sfxPlusButton.onClick.AddListener(OnSfxPlus);
        }

        private void OnDisable()
        {
            if (mainSlider != null) mainSlider.onValueChanged.RemoveListener(OnMainChanged);
            if (bgmSlider != null) bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);

            if (mainMinusButton != null) mainMinusButton.onClick.RemoveListener(OnMainMinus);
            if (mainPlusButton != null) mainPlusButton.onClick.RemoveListener(OnMainPlus);
            if (bgmMinusButton != null) bgmMinusButton.onClick.RemoveListener(OnBgmMinus);
            if (bgmPlusButton != null) bgmPlusButton.onClick.RemoveListener(OnBgmPlus);
            if (sfxMinusButton != null) sfxMinusButton.onClick.RemoveListener(OnSfxMinus);
            if (sfxPlusButton != null) sfxPlusButton.onClick.RemoveListener(OnSfxPlus);
        }

        /// <summary>
        /// Synchronizes UI slider positions, bar sprites, and labels with AudioManager's current volumes.
        /// </summary>
        public void SyncSlidersFromAudioManager()
        {
            AudioManager am = AudioManager.Instance;
            if (am == null)
            {
                return;
            }

            SetSliderNormalized(mainSlider, am.MainVolume);
            SetSliderNormalized(bgmSlider, am.BgmVolume);
            SetSliderNormalized(sfxSlider, am.SfxVolume);

            UpdateVisuals(mainBarImage, mainValueText, am.MainVolume);
            UpdateVisuals(bgmBarImage, bgmValueText, am.BgmVolume);
            UpdateVisuals(sfxBarImage, sfxValueText, am.SfxVolume);
        }

        private void OnMainChanged(float value)
        {
            float norm = NormalizeSliderValue(mainSlider, value);
            AudioManager.Instance.SetMainVolume(norm);
            UpdateVisuals(mainBarImage, mainValueText, norm);
        }

        private void OnBgmChanged(float value)
        {
            float norm = NormalizeSliderValue(bgmSlider, value);
            AudioManager.Instance.SetBgmVolume(norm);
            UpdateVisuals(bgmBarImage, bgmValueText, norm);
        }

        private void OnSfxChanged(float value)
        {
            float norm = NormalizeSliderValue(sfxSlider, value);
            AudioManager.Instance.SetSfxVolume(norm);
            UpdateVisuals(sfxBarImage, sfxValueText, norm);
        }

        private void OnMainMinus() => StepChannel(mainSlider, AudioManager.Instance.MainVolume, -1, v => AudioManager.Instance.SetMainVolume(v), mainBarImage, mainValueText);
        private void OnMainPlus() => StepChannel(mainSlider, AudioManager.Instance.MainVolume, 1, v => AudioManager.Instance.SetMainVolume(v), mainBarImage, mainValueText);
        private void OnBgmMinus() => StepChannel(bgmSlider, AudioManager.Instance.BgmVolume, -1, v => AudioManager.Instance.SetBgmVolume(v), bgmBarImage, bgmValueText);
        private void OnBgmPlus() => StepChannel(bgmSlider, AudioManager.Instance.BgmVolume, 1, v => AudioManager.Instance.SetBgmVolume(v), bgmBarImage, bgmValueText);
        private void OnSfxMinus() => StepChannel(sfxSlider, AudioManager.Instance.SfxVolume, -1, v => AudioManager.Instance.SetSfxVolume(v), sfxBarImage, sfxValueText);
        private void OnSfxPlus() => StepChannel(sfxSlider, AudioManager.Instance.SfxVolume, 1, v => AudioManager.Instance.SetSfxVolume(v), sfxBarImage, sfxValueText);

        private void StepChannel(
            UnityEngine.UI.Slider slider,
            float currentNorm,
            int deltaStep,
            System.Action<float> setter,
            UnityEngine.UI.Image barImage,
            TMPro.TextMeshProUGUI label)
        {
            AudioManager.Instance.PlaySFX("click");
            int totalSteps = GetStepCount(slider);
            int currentStep = Mathf.RoundToInt(Mathf.Clamp01(currentNorm) * totalSteps);
            int nextStep = Mathf.Clamp(currentStep + deltaStep, 0, totalSteps);
            float nextNorm = totalSteps > 0 ? (float)nextStep / totalSteps : 0f;

            SetSliderNormalized(slider, nextNorm);
            setter?.Invoke(nextNorm);
            UpdateVisuals(barImage, label, nextNorm);

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private int GetStepCount(UnityEngine.UI.Slider slider)
        {
            if (slider != null && slider.wholeNumbers && slider.maxValue > 1.01f)
            {
                return Mathf.Max(1, Mathf.RoundToInt(slider.maxValue));
            }

            if (sliderBarSprites != null && sliderBarSprites.Length > 1)
            {
                return sliderBarSprites.Length - 1;
            }

            return 12;
        }

        private static float NormalizeSliderValue(UnityEngine.UI.Slider slider, float rawValue)
        {
            if (slider != null && slider.wholeNumbers && slider.maxValue > 1.01f)
            {
                return Mathf.Clamp01(rawValue / slider.maxValue);
            }

            return Mathf.Clamp01(rawValue);
        }

        private static void SetSliderNormalized(UnityEngine.UI.Slider slider, float norm)
        {
            if (slider == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(norm);
            if (slider.wholeNumbers && slider.maxValue > 1.01f)
            {
                slider.SetValueWithoutNotify(Mathf.RoundToInt(clamped * slider.maxValue));
            }
            else
            {
                slider.SetValueWithoutNotify(clamped);
            }
        }

        private void UpdateVisuals(UnityEngine.UI.Image barImage, TMPro.TextMeshProUGUI label, float norm)
        {
            float clamped = Mathf.Clamp01(norm);
            if (barImage != null && sliderBarSprites != null && sliderBarSprites.Length > 0)
            {
                int idx = Mathf.Clamp(Mathf.RoundToInt(clamped * (sliderBarSprites.Length - 1)), 0, sliderBarSprites.Length - 1);
                if (sliderBarSprites[idx] != null)
                {
                    barImage.sprite = sliderBarSprites[idx];
                }
            }

            if (label != null)
            {
                label.text = Mathf.RoundToInt(clamped * 100f) + "%";
            }
        }
    }
}
