using System.Collections;
using System.Collections.Generic;
using ForestGame.Enemies;
using ForestGame.Items;
using ForestGame.Player;
using ForestGame.UI;
using UnityEngine;

namespace ForestGame.Managers
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene References")]
        public PlayerController playerController;
        public PlayerStats playerStats;
        public PlayerCombat playerCombat;
        public ForestAtmosphereController atmosphereController;
        public AmbientForestVfx ambientVfx;
        public GameHUD gameHUD;

        [Header("Stages (1 to 4 in Connected Forest)")]
        public List<StageData> stages = new List<StageData>();
        public GameObject[] stageBarriers;

        public GamePhase CurrentPhase { get; private set; }
        public int CurrentStageIndex { get; private set; }
        public StageData CurrentStageData
        {
            get
            {
                if (stages == null || stages.Count == 0) return null;
                int idx = Mathf.Clamp(CurrentStageIndex, 0, stages.Count - 1);
                return stages[idx];
            }
        }

        private EnemyBase[] _allEnemies;
        private PickupItem[] _allPickups;
        private BreakableCrate[] _allCrates;
        private float _elapsedTime;
        private int _enemiesDefeated;
        private Coroutine _hitStopCoroutine;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            _allEnemies = FindObjectsOfType<EnemyBase>(true);
            _allPickups = FindObjectsOfType<PickupItem>(true);
            _allCrates = FindObjectsOfType<BreakableCrate>(true);

            if (gameHUD != null && playerStats != null)
            {
                gameHUD.BindPlayer(playerStats, playerCombat);
            }

            PrepareMainMenu();
        }

        private void Update()
        {
            if (CurrentPhase == GamePhase.Playing)
            {
                _elapsedTime += Time.deltaTime;
            }
            else if (CurrentPhase == GamePhase.GameOver && Input.GetKeyDown(KeyCode.R))
            {
                RestartFullGameFromStage1();
            }
            else if (CurrentPhase == GamePhase.MainMenu && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
            {
                StartGameFromMainMenu();
            }
        }

        private void PrepareMainMenu()
        {
            CurrentStageIndex = 0;
            CurrentPhase = GamePhase.MainMenu;
            Time.timeScale = 1f;

            if (stages.Count > 0)
            {
                if (atmosphereController != null) atmosphereController.ApplyStageAtmosphere(stages[0], true);
                if (ambientVfx != null) ambientVfx.SetStage(1);
                if (playerController != null) playerController.TeleportTo(stages[0].playerSpawnPoint);
            }

            if (gameHUD != null)
            {
                gameHUD.ShowMainMenu(true);
                gameHUD.SetActiveBoss(null);
                gameHUD.ShowGameOver(false);
                gameHUD.ShowWinScreen(false);
                gameHUD.RefreshPlayerHUD();
            }
        }

        public void StartGameFromMainMenu()
        {
            if (gameHUD != null)
            {
                gameHUD.ShowMainMenu(false);
            }
            StartAtStage1(true);
        }

        private void StartAtStage1(bool immediateAtmosphere)
        {
            Time.timeScale = 1f;
            CurrentStageIndex = 0;
            CurrentPhase = GamePhase.Playing;
            _elapsedTime = 0f;
            _enemiesDefeated = 0;

            if (stages.Count > 0)
            {
                if (atmosphereController != null)
                {
                    atmosphereController.ApplyStageAtmosphere(stages[0], immediateAtmosphere);
                }
                if (ambientVfx != null)
                {
                    ambientVfx.SetStage(1);
                }
                if (playerController != null)
                {
                    playerController.TeleportTo(stages[0].playerSpawnPoint);
                }
            }

            if (stageBarriers != null)
            {
                for (int i = 0; i < stageBarriers.Length; i++)
                {
                    if (stageBarriers[i] != null) stageBarriers[i].SetActive(true);
                }
            }

            if (gameHUD != null)
            {
                gameHUD.ShowMainMenu(false);
                gameHUD.SetActiveBoss(null);
                gameHUD.ShowGameOver(false);
                gameHUD.ShowWinScreen(false);
                gameHUD.RefreshPlayerHUD();
                ShowBanner("Stage 1: Explore the forest & defeat the Guardian!", new Color(0.65f, 1f, 0.7f), 4f);
            }
        }

        public void TriggerHitStop(float duration = 0.04f)
        {
            if (CurrentPhase != GamePhase.Playing) return;
            if (_hitStopCoroutine != null)
            {
                StopCoroutine(_hitStopCoroutine);
            }
            _hitStopCoroutine = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            Time.timeScale = 0.06f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            _hitStopCoroutine = null;
        }

        public void FlashScreenVignette(Color color, float peakAlpha = 0.45f, float duration = 0.35f)
        {
            if (gameHUD != null)
            {
                gameHUD.FlashVignette(color, peakAlpha, duration);
            }
        }

        public void SetActiveBoss(BossEnemy boss)
        {
            if (gameHUD != null)
            {
                gameHUD.SetActiveBoss(boss);
            }
        }

        public void RegisterEnemyKill()
        {
            _enemiesDefeated++;
        }

        public void ShowBanner(string message, Color color, float duration = 3.2f)
        {
            if (gameHUD != null)
            {
                gameHUD.ShowBanner(message, color, duration);
            }
        }

        public void OnPlayerDied()
        {
            Time.timeScale = 1f;
            if (playerStats == null) return;

            if (playerStats.currentLives > 0)
            {
                StageData stage = CurrentStageData;
                Vector3 respawnPos = stage != null ? stage.playerSpawnPoint : new Vector3(0f, 1.1f, 6f);

                playerStats.RestoreFullHealth();
                playerStats.GrantSpawnInvulnerability(2.2f);
                if (playerController != null)
                {
                    playerController.TeleportTo(respawnPos);
                }

                ShowBanner("Life Lost! " + playerStats.currentLives + " lives remaining. Respawned at Stage " + (CurrentStageIndex + 1), new Color(1f, 0.65f, 0.25f), 3.6f);
            }
            else
            {
                CurrentPhase = GamePhase.GameOver;
                if (gameHUD != null)
                {
                    gameHUD.SetActiveBoss(null);
                    gameHUD.ShowGameOver(true);
                }
            }
        }

        public void RestartFullGameFromStage1()
        {
            Time.timeScale = 1f;

            if (_allEnemies != null)
            {
                for (int i = 0; i < _allEnemies.Length; i++)
                {
                    if (_allEnemies[i] != null) _allEnemies[i].ResetEnemy();
                }
            }

            if (_allCrates != null)
            {
                for (int i = 0; i < _allCrates.Length; i++)
                {
                    if (_allCrates[i] != null) _allCrates[i].ResetCrate();
                }
            }

            if (_allPickups != null)
            {
                for (int i = 0; i < _allPickups.Length; i++)
                {
                    if (_allPickups[i] != null) _allPickups[i].ResetItem();
                }
            }

            if (playerStats != null)
            {
                playerStats.ResetForFullGameRestart();
            }

            if (ThirdPersonCamera.Instance != null)
            {
                ThirdPersonCamera.Instance.ResetYaw();
            }

            StartAtStage1(false);
        }

        public void OnBossDefeated(BossEnemy boss)
        {
            if (gameHUD != null)
            {
                gameHUD.SetActiveBoss(null);
            }

            int barrierIdx = boss.stageNumber - 1;
            if (stageBarriers != null && barrierIdx >= 0 && barrierIdx < stageBarriers.Length && stageBarriers[barrierIdx] != null)
            {
                stageBarriers[barrierIdx].SetActive(false);
            }

            if (boss.stageNumber >= stages.Count)
            {
                Time.timeScale = 1f;
                CurrentPhase = GamePhase.Victory;
                if (gameHUD != null)
                {
                    gameHUD.ShowWinScreen(true, _elapsedTime, _enemiesDefeated);
                }
                ShowBanner("FINAL BOSS DEFEATED! VICTORY!", new Color(1f, 0.88f, 0.25f), 5f);
                return;
            }

            int nextIndex = boss.stageNumber;
            StageData completedStage = CurrentStageData;
            StageData nextStage = stages[nextIndex];

            Time.timeScale = 1f;
            CurrentPhase = GamePhase.AerialTransition;
            ShowBanner("Boss Defeated! Wings unleashed — flying to Stage " + nextStage.stageNumber + "...", new Color(0.45f, 0.95f, 1f), 3.2f);

            if (playerController != null)
            {
                playerController.StartAerialTransition(nextStage.playerSpawnPoint, 2.8f, () =>
                {
                    CompleteStageTransition(completedStage, nextIndex);
                });
            }
            else
            {
                CompleteStageTransition(completedStage, nextIndex);
            }
        }

        private void CompleteStageTransition(StageData completedStage, int nextIndex)
        {
            CurrentStageIndex = nextIndex;
            StageData nextStage = CurrentStageData;

            if (atmosphereController != null && nextStage != null)
            {
                atmosphereController.ApplyStageAtmosphere(nextStage, false);
            }

            if (ambientVfx != null && nextStage != null)
            {
                ambientVfx.SetStage(nextStage.stageNumber);
            }

            if (playerStats != null)
            {
                playerStats.ApplyStageUpgrade(completedStage);
                playerStats.GrantSpawnInvulnerability(1.5f);
                FlashScreenVignette(new Color(0.35f, 1f, 0.65f), 0.35f, 0.5f);
            }

            CurrentPhase = GamePhase.Playing;

            if (gameHUD != null)
            {
                gameHUD.RefreshPlayerHUD();
            }

            if (nextStage != null)
            {
                ShowBanner(nextStage.stageTitle + " — Full HP + Upgraded Power & Armor!", new Color(0.4f, 1f, 0.55f), 4f);
            }
        }
    }
}
