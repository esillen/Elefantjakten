using UnityEngine;

namespace ElephantHunt
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public sealed class ArrowProjectile : MonoBehaviour
    {
        private Rigidbody body;
        private GameState gameState;
        private bool spent;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (!spent && body.linearVelocity.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.LookRotation(body.linearVelocity.normalized, Vector3.up);
        }

        public void Launch(Vector3 velocity, GameState state)
        {
            gameState = state;
            body.linearVelocity = velocity;
            Destroy(gameObject, 12f);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (spent)
                return;

            spent = true;
            if (collision.collider.TryGetComponent(out AnimalWalker animal) && animal.Kill())
                gameState.RegisterAnimalKill();

            if (collision.collider.TryGetComponent(out ElephantTarget elephant))
            {
                elephant.Hit();
                gameState.HitElephant();
            }

            body.isKinematic = true;
            GetComponent<Collider>().enabled = false;
            transform.SetParent(collision.transform, true);
        }
    }
}
