using UnityEngine;

namespace ElephantHunt
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class HunterAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip arrowRelease;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
        }

        public void PlayArrowRelease()
        {
            if (arrowRelease != null)
                source.PlayOneShot(arrowRelease);
        }
    }
}
