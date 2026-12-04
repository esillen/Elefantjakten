using UnityEngine;

namespace ElephantHunt
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AnimalAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip[] deathClips;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
        }

        public void PlayDeath(int species)
        {
            if (deathClips == null || species < 0 || species >= deathClips.Length || deathClips[species] == null)
                return;

            source.Stop();
            source.pitch = Random.Range(0.94f, 1.06f);
            source.PlayOneShot(deathClips[species]);
        }

        public void Stop()
        {
            if (source != null)
                source.Stop();
        }
    }
}
