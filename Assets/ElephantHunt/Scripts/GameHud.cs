using System.Collections;
using UnityEngine;

namespace ElephantHunt
{
    public sealed class GameHud : MonoBehaviour
    {
        public const string MovementTutorial = "gå med WASD eller piltangenterna";
        public const string AimTutorial = "Sikta med musen. Håll in och släpp för att skjuta en pil";

        [SerializeField] private UnityEngine.UI.Text killText;
        [SerializeField] private UnityEngine.UI.Text speechText;
        [SerializeField] private GameObject christmasEndingOverlay;
        [SerializeField] private UnityEngine.UI.Image christmasEndingBackground;
        [SerializeField] private UnityEngine.UI.Text christmasEndingText;
        [SerializeField] private float christmasFadeDuration = 1.25f;
        [SerializeField] private float christmasTextFadeDuration = 0.35f;

        private Coroutine speechRoutine;
        private Coroutine christmasEndingRoutine;

        private void Awake()
        {
            if (christmasEndingOverlay != null)
                christmasEndingOverlay.SetActive(false);
            ShowTutorial(MovementTutorial);
        }

        public void SetKillCount(int count)
        {
            killText.text = $"Antal dödade djur: {count}";
        }

        public void ShowSpeech(string message, float seconds)
        {
            if (speechRoutine != null)
                StopCoroutine(speechRoutine);
            speechRoutine = StartCoroutine(ShowSpeechRoutine(message, seconds));
        }

        public void ShowTutorial(string message)
        {
            speechText.text = message;
            speechText.gameObject.SetActive(true);
        }

        public void HideTutorial()
        {
            speechText.gameObject.SetActive(false);
        }

        public void ShowChristmasEnding()
        {
            if (christmasEndingOverlay == null || christmasEndingBackground == null || christmasEndingText == null)
                return;

            if (christmasEndingRoutine != null)
                StopCoroutine(christmasEndingRoutine);
            christmasEndingRoutine = StartCoroutine(ShowChristmasEndingRoutine());
        }

        private IEnumerator ShowSpeechRoutine(string message, float seconds)
        {
            speechText.text = message;
            speechText.gameObject.SetActive(true);
            yield return new WaitForSeconds(seconds);
            speechText.gameObject.SetActive(false);
            speechRoutine = null;
        }

        private IEnumerator ShowChristmasEndingRoutine()
        {
            christmasEndingOverlay.transform.SetAsLastSibling();
            christmasEndingOverlay.SetActive(true);
            christmasEndingText.text = "Du skjöt elefanten! Koden till kupans juljakt är DJUGL";
            christmasEndingBackground.color = WithAlpha(Color.black, 0f);
            christmasEndingText.color = WithAlpha(Color.white, 0f);

            for (float elapsed = 0f; elapsed < christmasFadeDuration; elapsed += Time.unscaledDeltaTime)
            {
                christmasEndingBackground.color = WithAlpha(Color.black, Mathf.Clamp01(elapsed / christmasFadeDuration));
                yield return null;
            }
            christmasEndingBackground.color = Color.black;

            for (float elapsed = 0f; elapsed < christmasTextFadeDuration; elapsed += Time.unscaledDeltaTime)
            {
                christmasEndingText.color = WithAlpha(Color.white, Mathf.Clamp01(elapsed / christmasTextFadeDuration));
                yield return null;
            }
            christmasEndingText.color = Color.white;
            christmasEndingRoutine = null;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
