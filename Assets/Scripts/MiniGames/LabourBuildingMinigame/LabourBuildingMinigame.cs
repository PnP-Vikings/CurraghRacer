using UnityEngine;
using MiniGames;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;
using UnityEngine.Rendering;
using System;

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

        public TextMeshProUGUI BL1Text;
        public TextMeshProUGUI BL2Text;
        public TextMeshProUGUI BL3Text;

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

            if (timer % 10 == 0)
            {
                randomblock = UnityEngine.Random.Range(1, 4);
                randomitem = UnityEngine.Random.Range(1, 3);
            }

            if (randomblock == 1)
            {
                if (randomitem == 1)
                    BL1Text.text = "Block";
                if (randomitem == 2)
                    BL1Text.text = "Mortar";
                BL1 = true;
            }
            if (randomblock == 2)
            {
                if (randomitem == 1)
                    BL2Text.text = "Block";
                if (randomitem == 2)
                    BL2Text.text = "Mortar";
                BL2 = true;
            }
            if (randomblock == 3)
            {
                if (randomitem == 1)
                    BL3Text.text = "Block";
                if (randomitem == 2)
                    BL3Text.text = "Mortar";
                BL3 = true;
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
