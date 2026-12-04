using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElephantHunt
{
    public sealed class HunterController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform aimPivot;
        [SerializeField] private Transform arrowSpawn;
        [SerializeField] private ArrowProjectile arrowPrefab;
        [SerializeField] private TrajectoryPreview trajectoryPreview;
        [SerializeField] private GameState gameState;
        [SerializeField] private GameHud hud;

        [Header("Tuning")]
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float maxChargeSeconds = 2f;
        [SerializeField] private float minShotSpeed = 5.5f;
        [SerializeField] private float maxShotSpeed = 45f;
        [SerializeField] private float speechInterval = 14f;
        [SerializeField] private float tutorialMoveDistance = 2.5f;

        private float chargeStarted;
        private bool charging;
        private bool celebrating;
        private Vector3 celebrationBase;
        private HunterSpriteAnimator spriteAnimator;
        private HunterIntroSequence introSequence;
        private GameObject forwardIndicator;
        private float tutorialDistanceMoved;
        private bool aimUnlocked;
        private bool firstArrowShot;
        private HunterAudio hunterAudio;

        private void Awake()
        {
            spriteAnimator = GetComponent<HunterSpriteAnimator>();
            introSequence = GetComponent<HunterIntroSequence>();
            hunterAudio = GetComponent<HunterAudio>();
            Transform indicator = transform.Find("HunterForwardIndicator");
            forwardIndicator = indicator != null ? indicator.gameObject : null;
            SetForwardIndicator(false);
            aimPivot.localRotation = Quaternion.identity;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            hud.ShowTutorial(GameHud.MovementTutorial);
            SetForwardIndicator(true);
            StartCoroutine(RepeatSpeech());
        }

        private void Update()
        {
            if (celebrating)
            {
                transform.position = celebrationBase + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.35f;
                transform.Rotate(0f, 160f * Time.deltaTime, 0f, Space.World);
                return;
            }

            if (gameState.HasWon)
                return;

            HandleCursor();
            HandleMovement();
            HandleAim();
            HandleBow();
        }

        public void Celebrate()
        {
            charging = false;
            SetForwardIndicator(false);
            trajectoryPreview.Hide();
            if (spriteAnimator != null)
                spriteAnimator.Celebrate();
            celebrating = true;
            celebrationBase = transform.position;
        }

        private void HandleCursor()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HandleMovement()
        {
            if (Keyboard.current == null)
                return;

            Vector2 input = Vector2.zero;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;

            Vector3 motion = new Vector3(input.x, 0f, input.y).normalized;
            if (spriteAnimator != null)
                spriteAnimator.SetMoving(motion.sqrMagnitude > 0f);
            transform.position += motion * (moveSpeed * Time.deltaTime);
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, -8f, 8f), transform.position.y, Mathf.Clamp(transform.position.z, 7f, 16f));

            if (!aimUnlocked && motion.sqrMagnitude > 0f)
            {
                tutorialDistanceMoved += moveSpeed * Time.deltaTime;
                if (tutorialDistanceMoved >= tutorialMoveDistance)
                {
                    aimUnlocked = true;
                    hud.ShowTutorial(GameHud.AimTutorial);
                }
            }
        }

        private void HandleAim()
        {
            if (!aimUnlocked || Mouse.current == null || Cursor.lockState != CursorLockMode.Locked)
                return;

            float horizontalDelta = Mouse.current.delta.ReadValue().x * mouseSensitivity;
            transform.Rotate(0f, horizontalDelta, 0f, Space.World);
        }

        private void HandleBow()
        {
            if (!aimUnlocked || Mouse.current == null || Cursor.lockState != CursorLockMode.Locked)
                return;

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                charging = true;
                chargeStarted = Time.time;
                SetForwardIndicator(false);
            }

            if (charging && Mouse.current.leftButton.isPressed)
            {
                float charge = Mathf.Clamp01((Time.time - chargeStarted) / maxChargeSeconds);
                float speed = ShotSpeed(charge);
                if (spriteAnimator != null)
                    spriteAnimator.SetCharge(true, charge);
                trajectoryPreview.Show(arrowSpawn.position, arrowSpawn.forward * speed);
            }

            if (charging && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                float charge = Mathf.Clamp01((Time.time - chargeStarted) / maxChargeSeconds);
                Shoot(ShotSpeed(charge));
                charging = false;
                SetForwardIndicator(true);
                if (!firstArrowShot)
                {
                    firstArrowShot = true;
                    hud.HideTutorial();
                }
                if (spriteAnimator != null)
                    spriteAnimator.SetCharge(false, 0f);
                trajectoryPreview.Hide();
            }
        }

        private void Shoot(float speed)
        {
            if (hunterAudio != null)
                hunterAudio.PlayArrowRelease();
            ArrowProjectile arrow = Instantiate(arrowPrefab, arrowSpawn.position, arrowSpawn.rotation);
            arrow.Launch(arrowSpawn.forward * speed, gameState);
        }

        private float ShotSpeed(float charge) =>
            Mathf.Lerp(minShotSpeed, maxShotSpeed, Mathf.SmoothStep(0f, 1f, charge));

        private void SetForwardIndicator(bool visible)
        {
            if (forwardIndicator != null && forwardIndicator.activeSelf != visible)
                forwardIndicator.SetActive(visible);
        }

        private IEnumerator RepeatSpeech()
        {
            while (!gameState.HasWon)
            {
                yield return new WaitForSeconds(speechInterval);
                if (!gameState.HasWon)
                    introSequence.ShowReminder(2.5f);
            }
        }
    }
}
