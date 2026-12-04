using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElephantHunt
{
    public sealed class AnimalSpawner : MonoBehaviour
    {
        [SerializeField] private AnimalWalker animalPrefab;
        [SerializeField] private float spawnInterval = 4.5f;
        [SerializeField] private int initialAnimals = 3;
        [SerializeField] private int poolSize = 8;
        [SerializeField] private Vector2 clearingCenter = new Vector2(0f, 7f);
        [SerializeField] private float clearingHalfWidth = 13f;
        [SerializeField] private float clearingHalfDepth = 10f;
        [SerializeField] private float bushOvershoot = 1f;

        [Header("Boundary Angles (0=right, 90=far, 180=left, 270=camera)")]
        [SerializeField] private Vector2 fromBlockedAngleRange = new Vector2(180f, 360f);
        [SerializeField] private Vector2 toBlockedAngleRange = new Vector2(180f, 360f);
        [SerializeField, Range(0f, 180f)] private float minimumTravelAngle = 80f;

        private bool celebrating;
        private readonly Queue<AnimalWalker> pool = new Queue<AnimalWalker>();

        private void Awake()
        {
            for (int i = 0; i < poolSize; i++)
                pool.Enqueue(CreatePooledAnimal());
        }

        private IEnumerator Start()
        {
            for (int i = 0; i < initialAnimals; i++)
                Spawn();

            while (!celebrating)
            {
                yield return new WaitForSeconds(spawnInterval);
                Spawn();
            }
        }

        public void CelebrateSurvivors()
        {
            celebrating = true;
            foreach (AnimalWalker animal in GetComponentsInChildren<AnimalWalker>())
                animal.Celebrate();
        }

        private void Spawn()
        {
            float fromAngle = RandomAllowedAngle(fromBlockedAngleRange);
            float toAngle = RandomAllowedAngle(toBlockedAngleRange);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(fromAngle, toAngle)) >= minimumTravelAngle)
                    break;
                toAngle = RandomAllowedAngle(toBlockedAngleRange);
            }

            Vector3 start = BoundaryPoint(fromAngle, bushOvershoot);
            Vector3 destination = BoundaryPoint(toAngle, bushOvershoot);

            AnimalWalker animal = pool.Count > 0 ? pool.Dequeue() : CreatePooledAnimal();
            animal.transform.SetPositionAndRotation(start, Quaternion.identity);
            animal.transform.localScale = Vector3.one;
            animal.Configure(destination, this);
            animal.gameObject.SetActive(true);
        }

        internal void Release(AnimalWalker animal)
        {
            if (!animal.gameObject.activeSelf)
                return;

            animal.gameObject.SetActive(false);
            pool.Enqueue(animal);
        }

        private AnimalWalker CreatePooledAnimal()
        {
            AnimalWalker animal = Instantiate(animalPrefab, transform);
            animal.gameObject.SetActive(false);
            return animal;
        }

        private static float RandomAllowedAngle(Vector2 blockedRange)
        {
            for (int attempt = 0; attempt < 64; attempt++)
            {
                float angle = Random.Range(0f, 360f);
                if (!IsBlocked(angle, blockedRange))
                    return angle;
            }

            return Mathf.Repeat(blockedRange.y + 0.01f, 360f);
        }

        private static bool IsBlocked(float angle, Vector2 blockedRange)
        {
            float start = Mathf.Repeat(blockedRange.x, 360f);
            float end = Mathf.Repeat(blockedRange.y, 360f);
            if (Mathf.Approximately(start, end))
                return false;
            return start < end
                ? angle >= start && angle <= end
                : angle >= start || angle <= end;
        }

        private Vector3 BoundaryPoint(float angleDegrees, float overshoot)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            float radiusScale = 1f + overshoot / Mathf.Max(clearingHalfWidth, clearingHalfDepth);
            return new Vector3(
                clearingCenter.x + Mathf.Cos(angle) * clearingHalfWidth * radiusScale,
                -0.04f,
                clearingCenter.y + Mathf.Sin(angle) * clearingHalfDepth * radiusScale);
        }
    }
}
