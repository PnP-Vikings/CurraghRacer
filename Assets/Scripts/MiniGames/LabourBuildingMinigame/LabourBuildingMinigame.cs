using UnityEngine;
using MiniGames;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;
using UnityEngine.Rendering;

namespace MiniGames.LabourBuildingMinigame
{
    public class LabourBuildingMinigame : MonoBehaviour, MiniGame
    {
        private MiniGameManager gameManager;
        private MiniGameData gameData;
        public PlayerObject player;
        private float score;
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI timerText;
        public TextMeshProUGUI gameText;

        public GameObject BlockLayer1;
        public GameObject BlockLayer2;
        public GameObject BlockLayer3;

        private bool BL1 = false;
        private bool BL2 = false;
        private bool BL3 = false;

        private int randomblock;
        private int randomitem;
        private float timer = 60;

        public void Initialize(MiniGameManager manager, MiniGameData data)
        {
            gameManager = manager;
            gameData = data;

        }

        public void StartGame()
        {
            
        }

        public void Start()
        {
           
        }

        public void Update()
        {
            UpdateGame();
        }

        public void UpdateGame()
        {
            timer -= Time.deltaTime;
            timerText.text = Mathf.RoundToInt(timer).ToString();

            if (timer <= 0)
            {
                EndGame();
            }

            if (timer % 5 == 0)
            {
                randomblock = Random.Range(1, 4);
                randomitem = Random.Range(1, 3);
            }
        }

        public void EndGame()
        {
            player.playerSpeed = 0;
        }

        public int GetCurrentScore()
        {
            return 1;
        }

        public bool IsGameComplete()
        {
            return true;
        }
    }
}
