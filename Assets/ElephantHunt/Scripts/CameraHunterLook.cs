using UnityEngine;

namespace ElephantHunt
{
    public sealed class CameraHunterLook : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 focusOffset = new Vector3(0f, 1.25f, 0f);
        [SerializeField] private float rotationSpeed = 5f;

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 direction = target.position + focusOffset - transform.position;
            Quaternion desiredRotation = Quaternion.LookRotation(direction, Vector3.up);
            float blend = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
        }

        public void StopTracking()
        {
            enabled = false;
        }
    }
}
