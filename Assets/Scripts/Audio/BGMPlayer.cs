using UnityEngine;

namespace Gamitech.Audio
{
    /// <summary>
    /// Scene-level BGM player that triggers AudioManager.PlayBGM by ID with smooth crossfade.
    /// </summary>
    public class BGMPlayer : MonoBehaviour
    {
        [SerializeField] private string bgmId = "menu";
        [SerializeField] private float transitionDuration = 0.75f;
        [SerializeField] private bool playOnStart = true;

        public string BgmId => bgmId;

        private void Start()
        {
            if (playOnStart && !string.IsNullOrEmpty(bgmId))
            {
                AudioManager.Instance.PlayBGM(bgmId, transitionDuration);
            }
        }

        /// <summary>
        /// Plays the configured BGM ID on demand.
        /// </summary>
        public void PlayConfigured()
        {
            if (!string.IsNullOrEmpty(bgmId))
            {
                AudioManager.Instance.PlayBGM(bgmId, transitionDuration);
            }
        }

        /// <summary>
        /// Switches to another BGM ID with crossfade transition.
        /// </summary>
        public void PlayTrack(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                bgmId = id;
                AudioManager.Instance.PlayBGM(id, transitionDuration);
            }
        }
    }
}

