using System.Collections;
using UnityEngine;

namespace ElephantHunt
{
    public sealed class CameraReveal : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private CameraHunterLook cameraTracking;
        [SerializeField] private Transform revealView;
        [SerializeField] private Transform revealFocus;
        [SerializeField] private float duration = 3.5f;

        public void Reveal(System.Action onComplete = null)
        {
            cameraTracking.StopTracking();
            StartCoroutine(RevealRoutine(onComplete));
        }

        private IEnumerator RevealRoutine(System.Action onComplete)
        {
            targetCamera.transform.SetParent(null, true);
            Vector3 startPosition = targetCamera.transform.position;
            Quaternion startRotation = targetCamera.transform.rotation;

            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                targetCamera.transform.position = Vector3.Lerp(startPosition, revealView.position, t);
                Quaternion look = Quaternion.LookRotation(revealFocus.position - targetCamera.transform.position, Vector3.up);
                targetCamera.transform.rotation = Quaternion.Slerp(startRotation, look, t);
                yield return null;
            }

            targetCamera.transform.position = revealView.position;
            targetCamera.transform.LookAt(revealFocus);
            onComplete?.Invoke();
        }
    }
}
