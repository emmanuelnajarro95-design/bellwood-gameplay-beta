using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace SkyWeather
{
    /// <summary>Lightning (flash in the sky and in the light) and delayed thunder. Without a thunder clip there is only light.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    [AddComponentMenu("Sky and Weather/Storm")]
    public sealed class Storm : MonoBehaviour
    {
        [Tooltip("Thunder sounds (one is picked at random). Optional.")]
        [FormerlySerializedAs("truenos")]
        [SerializeField] private AudioClip[] thunderClips = new AudioClip[0];

        [Tooltip("Minimum seconds between lightning strikes.")]
        [Range(1f, 30f)]
        [FormerlySerializedAs("intervaloMinimo")]
        [SerializeField] private float minInterval = 6f;

        [Tooltip("Maximum seconds between lightning strikes.")]
        [Range(2f, 60f)]
        [FormerlySerializedAs("intervaloMaximo")]
        [SerializeField] private float maxInterval = 16f;

        private AudioSource audioSource;
        private SkyController sky;
        private float timeToNextLightning;
        private Coroutine flashRoutine;

        /// <summary>Raised on every lightning strike (useful to light up interiors or scare NPCs).</summary>
        public event System.Action Lightning;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D ambience
        }

        private void Start()
        {
            sky = GetComponent<SkyController>();
            if (sky == null) sky = SkyController.Instance;
            ScheduleNext();
        }

        private void Update()
        {
            if (sky == null) sky = SkyController.Instance;
            if (sky == null) return;
            if (sky.BlendState.StormWeight < 0.05f || !sky.Budget.Lightning) return;

            timeToNextLightning -= Time.deltaTime;
            if (timeToNextLightning > 0f) return;
            TriggerLightning();
            ScheduleNext();
        }

        private void ScheduleNext()
        {
            timeToNextLightning = Random.Range(minInterval, Mathf.Max(minInterval, maxInterval));
        }

        /// <summary>Triggers a lightning strike right now (even without a storm).</summary>
        public void TriggerLightning()
        {
            if (sky == null) sky = SkyController.Instance;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
            // Thunder delay as if the bolt struck 200–900 m away.
            StartCoroutine(ThunderRoutine(Random.Range(0.6f, 2.6f)));
            Lightning?.Invoke();
        }

        private IEnumerator FlashRoutine()
        {
            if (sky == null) yield break;
            sky.TriggerLightningFlash(1.2f);
            yield return new WaitForSeconds(0.06f);
            sky.ClearLightningFlash();
            yield return new WaitForSeconds(0.04f);
            // Second, weaker flash (forked bolt).
            sky.TriggerLightningFlash(0.7f);
            yield return new WaitForSeconds(0.08f);
            sky.ClearLightningFlash();
            flashRoutine = null;
        }

        private IEnumerator ThunderRoutine(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (thunderClips == null || thunderClips.Length == 0) yield break;
            var clip = thunderClips[Random.Range(0, thunderClips.Length)];
            if (clip != null) audioSource.PlayOneShot(clip, Random.Range(0.6f, 1.0f));
        }
    }
}
