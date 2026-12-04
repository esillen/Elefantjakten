using UnityEngine;

namespace ElephantHunt
{
    public sealed class VegetationSpriteVariant : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] variants;

        private void Awake()
        {
            if (variants == null || variants.Length == 0)
                return;

            int hash = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 29f + transform.position.z * 53f));
            spriteRenderer.sprite = variants[hash % variants.Length];
        }
    }
}
