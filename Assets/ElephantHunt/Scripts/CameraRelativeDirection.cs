using UnityEngine;

namespace ElephantHunt
{
    public static class CameraRelativeDirection
    {
        public static int EightWayIndex(Transform subject, Camera camera)
        {
            Vector3 subjectForward = Vector3.ProjectOnPlane(subject.forward, Vector3.up);
            Vector3 towardCamera = Vector3.ProjectOnPlane(-camera.transform.forward, Vector3.up);
            if (subjectForward.sqrMagnitude < 0.001f || towardCamera.sqrMagnitude < 0.001f)
                return 0;

            float angle = Vector3.SignedAngle(subjectForward.normalized, towardCamera.normalized, Vector3.up);
            return (Mathf.RoundToInt(angle / 45f) + 8) % 8;
        }

        public static bool FacesScreenLeft(Transform subject, Camera camera)
        {
            Vector3 subjectForward = Vector3.ProjectOnPlane(subject.forward, Vector3.up);
            Vector3 cameraRight = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up);
            return Vector3.Dot(subjectForward, cameraRight) < 0f;
        }
    }
}
