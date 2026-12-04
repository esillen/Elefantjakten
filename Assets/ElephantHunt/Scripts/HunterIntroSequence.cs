using System.Collections;
using UnityEngine;

namespace ElephantHunt
{
    public sealed class HunterIntroSequence : MonoBehaviour
    {
        [SerializeField] private HunterController hunterController;
        [SerializeField] private GameObject speechBubble;
        [SerializeField] private float speechDuration = 2.6f;
        [SerializeField] private float turnDuration = 0.8f;

        private AnimalSpawner animalSpawner;
        private Coroutine reminderRoutine;

        private void Awake()
        {
            animalSpawner = FindAnyObjectByType<AnimalSpawner>();
            hunterController.enabled = false;
            if (animalSpawner != null)
                animalSpawner.enabled = false;
            speechBubble.SetActive(false);
        }

        private IEnumerator Start()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                BeginGame();
                yield break;
            }

            Vector3 towardCamera = camera.transform.position - transform.position;
            towardCamera.y = 0f;
            if (towardCamera.sqrMagnitude < 0.001f)
                towardCamera = -transform.forward;

            Quaternion facingCamera = Quaternion.LookRotation(towardCamera.normalized, Vector3.up);
            Quaternion facingAway = Quaternion.LookRotation(-towardCamera.normalized, Vector3.up);
            transform.rotation = facingCamera;
            speechBubble.SetActive(true);

            yield return new WaitForSeconds(speechDuration);
            speechBubble.SetActive(false);

            float elapsed = 0f;
            while (elapsed < turnDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / turnDuration));
                transform.rotation = Quaternion.Slerp(facingCamera, facingAway, t);
                yield return null;
            }

            transform.rotation = facingAway;
            BeginGame();
        }

        private void BeginGame()
        {
            if (animalSpawner != null)
                animalSpawner.enabled = true;
            hunterController.enabled = true;
        }

        public void ShowReminder(float seconds)
        {
            if (reminderRoutine != null)
                StopCoroutine(reminderRoutine);
            reminderRoutine = StartCoroutine(ShowReminderRoutine(seconds));
        }

        private IEnumerator ShowReminderRoutine(float seconds)
        {
            speechBubble.SetActive(true);
            yield return new WaitForSeconds(seconds);
            speechBubble.SetActive(false);
            reminderRoutine = null;
        }
    }
}
