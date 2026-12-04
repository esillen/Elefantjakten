using UnityEngine;

namespace ElephantHunt
{
    public sealed class HunterSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] sprites;
        [SerializeField] private Sprite[] aimDirectionSprites;
        [SerializeField] private float walkFramesPerSecond = 6f;

        private Camera targetCamera;
        private bool moving;
        private bool charging;
        private bool celebrating;
        private float charge;

        private void Update()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
            if (targetCamera == null || sprites == null || sprites.Length < 48)
                return;

            int row;
            if (celebrating)
                row = 5;
            else if (charging)
                row = charge < 0.55f ? 3 : 4;
            else if (moving)
                row = 1 + Mathf.FloorToInt(Time.time * walkFramesPerSecond) % 2;
            else
                row = 0;

            int direction = CameraRelativeDirection.EightWayIndex(transform, targetCamera);
            spriteRenderer.flipX = false;
            if (charging && aimDirectionSprites != null && aimDirectionSprites.Length >= 8)
            {
                if (direction == 7)
                {
                    spriteRenderer.sprite = aimDirectionSprites[1];
                    spriteRenderer.flipX = true;
                }
                else
                {
                    spriteRenderer.sprite = aimDirectionSprites[direction];
                }
            }
            else
                spriteRenderer.sprite = sprites[row * 8 + direction];
        }

        public void SetMoving(bool value) => moving = value;

        public void SetCharge(bool active, float value)
        {
            charging = active;
            charge = value;
        }

        public void Celebrate()
        {
            charging = false;
            celebrating = true;
        }

    }
}
