using UnityEngine;

namespace ElephantHunt
{
    public sealed class GameState : MonoBehaviour
    {
        [SerializeField] private GameHud hud;
        [SerializeField] private CameraReveal cameraReveal;
        [SerializeField] private HunterController hunter;
        [SerializeField] private AnimalSpawner animalSpawner;

        public bool HasWon { get; private set; }
        public int KilledAnimals { get; private set; }

        private bool christmasHuntEnabled;

        private void Awake()
        {
            christmasHuntEnabled = WebQueryParameters.IsTrue("kupans-juljakt");
        }

        private void Start()
        {
            hud.SetKillCount(0);
        }

        public void RegisterAnimalKill()
        {
            if (HasWon)
                return;

            KilledAnimals++;
            hud.SetKillCount(KilledAnimals);
        }

        public void HitElephant()
        {
            if (HasWon)
                return;

            HasWon = true;
            hud.ShowSpeech("Jag sköt elefanten!!", 1000f);
            hunter.Celebrate();
            animalSpawner.CelebrateSurvivors();
            System.Action afterReveal = christmasHuntEnabled ? hud.ShowChristmasEnding : null;
            cameraReveal.Reveal(afterReveal);
        }
    }
}
