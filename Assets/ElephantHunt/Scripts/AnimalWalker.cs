using UnityEngine;

namespace ElephantHunt
{
    public sealed class AnimalWalker : MonoBehaviour
    {
        [SerializeField] private float speed = 2.2f;
        [SerializeField] private float lifetime = 22f;

        private Vector3 direction;
        private Vector3 destination;
        private bool hasDestination;
        private bool dead;
        private bool celebrating;
        private Vector3 celebrationBase;
        private float phase;
        private AnimalSpriteAnimator spriteAnimator;
        private AnimalSpawner owner;
        private Collider[] hitboxes;
        private float despawnAt;

        private void Awake()
        {
            spriteAnimator = GetComponent<AnimalSpriteAnimator>();
            hitboxes = GetComponentsInChildren<Collider>(true);
        }

        private void Start()
        {
            phase = Random.value * 10f;
        }

        private void Update()
        {
            if (dead)
            {
                if (Time.time >= despawnAt)
                    Despawn();
                return;
            }

            if (celebrating)
            {
                transform.position = celebrationBase + Vector3.up * (0.25f + Mathf.Sin(Time.time * 7f + phase) * 0.2f);
                transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
                return;
            }

            transform.position += direction * (speed * Time.deltaTime);
            if (hasDestination && Vector3.Dot(destination - transform.position, direction) <= 0f)
                Despawn();
            else if (Time.time >= despawnAt)
                Despawn();
        }

        public void Configure(Vector3 travelDestination, AnimalSpawner spawner)
        {
            owner = spawner;
            destination = travelDestination;
            direction = (destination - transform.position).normalized;
            hasDestination = true;
            dead = false;
            celebrating = false;
            despawnAt = Time.time + lifetime;
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            foreach (Collider hitbox in hitboxes)
                hitbox.enabled = true;
            if (spriteAnimator != null)
                spriteAnimator.ResetForReuse();
        }

        public bool Kill()
        {
            if (dead)
                return false;

            dead = true;
            foreach (Collider hitbox in hitboxes)
                hitbox.enabled = false;
            if (spriteAnimator != null)
                spriteAnimator.SetDead();
            return true;
        }

        public void Celebrate()
        {
            if (dead)
                return;

            celebrating = true;
            celebrationBase = transform.position;
            if (spriteAnimator != null)
                spriteAnimator.SetCelebrating();
        }

        private void Despawn()
        {
            if (owner != null)
                owner.Release(this);
            else
                gameObject.SetActive(false);
        }
    }
}
