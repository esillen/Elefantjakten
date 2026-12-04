using UnityEngine;

namespace ElephantHunt
{
    public sealed class ElephantTarget : MonoBehaviour
    {
        [SerializeField] private Renderer[] revealRenderers;

        private void Awake()
        {
            SetVisible(false);
        }

        public void Hit()
        {
            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            foreach (Renderer item in revealRenderers)
                item.enabled = visible;
        }
    }
}
