using Gamitech.Audio;
using UnityEngine;

namespace Gamitech.UI
{
    /// <summary>
    /// Binds Main, BGM, and SFX sliders in Panel_Settings to AudioManager.Instance.
    /// </summary>
    public class SettingsAudioUI : MonoBehaviour
    {
        [Header("Volume Sliders")]
        [SerializeField] private UnityEngine.UI.Slider mainSlider;
        [SerializeField] private UnityEngine.UI.Slider bgmSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;

        [Header("Optional Percentage Labels")]
        [SerializeField] private TMPro.TextMeshProUGUI mainValueText;
        [SerializeField] private TMPro.TextMeshProUGUI bgmValueText;
        [SerializeField] private TMPro.TextMeshProUGUI sfxValueText;

        private void OnEnable()
        {
            SyncSlidersFromAudioManager();

            if (mainSlider != null)
            {
                mainSlider.onValueChanged.AddListener(OnMainChanged);
            }

            if (bgmSlider != null)
            {
                bgmSlider.onValueChanged.AddListener(OnBgmChanged);
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            }
        }

        private void OnDisable()
        {
            if (mainSlider != null)
            {
                mainSlider.onValueChanged.RemoveListener(OnMainChanged);
            }

            if (bgmSlider != null)
            {
                bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            }
        }

        /// <summary>
        /// Synchronizes UI slider positions and labels with AudioManager's current volumes.
        /// </summary>
        public void SyncSlidersFromAudioManager()
        {
            AudioManager am = AudioManager.Instance;
            if (am == null)
            {
                return;
            }

            if (mainSlider != null)
            {
                mainSlider.SetValueWithoutNotify(am.MainVolume);
            }

            if (bgmSlider != null)
            {
                bgmSlider.SetValueWithoutNotify(am.BgmVolume);
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(am.SfxVolume);
            }

            UpdateLabel(mainValueText, am.MainVolume);
            UpdateLabel(bgmValueText, am.BgmVolume);
            UpdateLabel(sfxValueText, am.SfxVolume);
        }

        private void OnMainChanged(float value)
        {
            AudioManager.Instance.SetMainVolume(value);
            UpdateLabel(mainValueText, value);
        }

        private void OnBgmChanged(float value)
        {
            AudioManager.Instance.SetBgmVolume(value);
            UpdateLabel(bgmValueText, value);
        }

        private void OnSfxChanged(float value)
        {
            AudioManager.Instance.SetSfxVolume(value);
            UpdateLabel(sfxValueText, value);
        }

        private static void UpdateLabel(TMPro.TextMeshProUGUI label, float value)
        {
            if (label != null)
            {
                label.text = Mathf.RoundToInt(value * 100f) + "%";
            }
        }
    }
}

