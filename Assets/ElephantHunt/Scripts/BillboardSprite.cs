using UnityEngine;

namespace ElephantHunt
{
    public sealed class BillboardSprite : MonoBehaviour
    {
        [SerializeField] private bool lockPitch = true;

        private Camera targetCamera;

        private void LateUpdate()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
            if (targetCamera == null)
                return;

            Vector3 direction = targetCamera.transform.forward;
            if (lockPitch)
                direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
    }
}
