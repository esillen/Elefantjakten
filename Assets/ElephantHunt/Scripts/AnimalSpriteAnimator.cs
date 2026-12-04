using UnityEngine;

namespace ElephantHunt
{
    public sealed class AnimalSpriteAnimator : MonoBehaviour
    {
        private static readonly int[] AtlasDirectionByCameraDirection = { 6, 5, 4, 3, 2, 1, 0, 7 };

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform visual;
        [SerializeField] private BoxCollider hitbox;
        [SerializeField] private Sprite[] sprites;
        [SerializeField] private Sprite[] hitSprites;
        [SerializeField] private float framesPerSecond = 5f;

        private Camera targetCamera;
        private int species;
        private bool dead;
        private bool celebrating;
        private Vector3 baseScale;
        private float hitStarted;
        private AnimalAudio animalAudio;

        private void Awake()
        {
            baseScale = visual.localScale;
            animalAudio = GetComponent<AnimalAudio>();
            ResetForReuse();
        }

        private void Update()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
            if (targetCamera == null || sprites == null || sprites.Length < 80)
                return;

            if (dead)
            {
                if (hitSprites == null || hitSprites.Length < 10)
                    return;
                int hitFrame = Mathf.Min(1, Mathf.FloorToInt((Time.time - hitStarted) * 7f));
                spriteRenderer.sprite = hitSprites[hitFrame * 5 + species];
                spriteRenderer.flipX = CameraRelativeDirection.FacesScreenLeft(transform, targetCamera);
                return;
            }

            int frame = Mathf.FloorToInt(Time.time * framesPerSecond) % 2;
            int row = species * 2 + frame;
            int cameraDirection = CameraRelativeDirection.EightWayIndex(transform, targetCamera);
            spriteRenderer.flipX = false;
            spriteRenderer.sprite = sprites[row * 8 + AtlasDirectionByCameraDirection[cameraDirection]];

            if (celebrating)
                visual.localScale = baseScale * (1f + Mathf.Sin(Time.time * 9f) * 0.12f);
        }

        public void SetDead()
        {
            dead = true;
            hitStarted = Time.time;
            celebrating = false;
            if (animalAudio != null)
                animalAudio.PlayDeath(species);
        }

        public void SetCelebrating()
        {
            if (!dead)
                celebrating = true;
        }

        public void ResetForReuse()
        {
            int hash = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 17f + transform.position.z * 31f));
            species = hash % 5;
            dead = false;
            celebrating = false;
            visual.localScale = baseScale;
            spriteRenderer.flipX = false;
            if (animalAudio != null)
                animalAudio.Stop();
            ConfigureHitbox();
        }

        private void ConfigureHitbox()
        {
            if (hitbox == null)
                hitbox = GetComponent<BoxCollider>();
            if (hitbox == null)
                return;

            switch (species)
            {
                case 0: // Deer
                    hitbox.size = new Vector3(0.85f, 2.05f, 1.55f);
                    hitbox.center = new Vector3(0f, 1.025f, 0f);
                    break;
                case 1: // Boar
                    hitbox.size = new Vector3(1.05f, 1.35f, 2.3f);
                    hitbox.center = new Vector3(0f, 0.675f, 0f);
                    break;
                case 2: // Jaguar
                    hitbox.size = new Vector3(0.8f, 1.2f, 2.2f);
                    hitbox.center = new Vector3(0f, 0.6f, 0f);
                    break;
                case 3: // Tapir
                    hitbox.size = new Vector3(1f, 1.45f, 2.2f);
                    hitbox.center = new Vector3(0f, 0.725f, 0f);
                    break;
                default: // Capybara
                    hitbox.size = new Vector3(0.8f, 1.1f, 1.8f);
                    hitbox.center = new Vector3(0f, 0.55f, 0f);
                    break;
            }
        }
    }
}
