using ForestGame.Enemies;
using ForestGame.Items;
using ForestGame.Managers;
using ForestGame.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ForestGame.UI
{
    /// <summary>
    /// Standard UnityEngine.UI HUD (zero TextMeshPro dependencies).
    /// Includes Main Menu, Screen Vignette Flash, smooth trailing HP bars,
    /// 3 Lives hearts, 5 Aid Item slots with active buff timers, Boss Bar, Game Over, and Win Screen.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Main Menu")]
        public GameObject mainMenuPanel;
        public Button startGameButton;

        [Header("Screen Vignette Flash")]
        public Image vignetteImage;

        [Header("Player Status UI")]
        public RectTransform healthFillRect;
        public RectTransform healthTrailRect;
        public Text healthText;
        public Text livesText;
        public Image[] lifeIcons;
        public Text stageText;
        public Text statsText;
        public Text buffsText;

        [Header("Aid Items Hotbar (1-5)")]
        public Text[] itemCountTexts;
        public Image[] itemSlotHighlights;
        public RectTransform[] itemTimerFillRects;
        public Button[] itemButtons;

        [Header("Boss UI")]
        public GameObject bossPanel;
        public Text bossNameText;
        public RectTransform bossHealthFillRect;
        public RectTransform bossHealthTrailRect;
        public Text bossHealthText;

        [Header("Banner & Controls")]
        public GameObject bannerPanel;
        public Text bannerText;
        public GameObject controlsHelpPanel;

        [Header("End Screens")]
        public GameObject gameOverPanel;
        public Button restartFromStage1Button;
        public GameObject winPanel;
        public Text winStatsText;
        public Button playAgainButton;

        private PlayerStats _playerStats;
        private PlayerCombat _playerCombat;
        private BossEnemy _activeBoss;
        private float _bannerTimer;

        private float _playerHpTarget = 1f;
        private float _playerHpTrail = 1f;
        private float _bossHpTarget = 1f;
        private float _bossHpTrail = 1f;

        private Color _vignetteColor = Color.red;
        private float _vignetteAlpha = 0f;
        private float _vignetteDuration = 0.35f;
        private float _vignetteTimer = 0f;

        private void Awake()
        {
            if (vignetteImage != null && vignetteImage.sprite == null)
            {
                vignetteImage.sprite = CreateRuntimeVignetteSprite();
            }
        }

        public void BindPlayer(PlayerStats stats, PlayerCombat combat)
        {
            if (_playerStats != null)
            {
                _playerStats.OnStatsChanged -= RefreshPlayerHUD;
            }

            _playerStats = stats;
            _playerCombat = combat;

            if (_playerStats != null)
            {
                _playerStats.OnStatsChanged += RefreshPlayerHUD;
            }

            RefreshPlayerHUD();
        }

        private void Start()
        {
            if (bossPanel != null && (_activeBoss == null || !_activeBoss.IsAlive)) bossPanel.SetActive(false);
            if (bannerPanel != null && _bannerTimer <= 0f) bannerPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);

            if (startGameButton != null)
            {
                startGameButton.onClick.AddListener(OnStartGameClicked);
            }

            if (restartFromStage1Button != null)
            {
                restartFromStage1Button.onClick.AddListener(OnRestartClicked);
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(OnRestartClicked);
            }

            if (itemButtons != null)
            {
                for (int i = 0; i < itemButtons.Length && i < 5; i++)
                {
                    if (itemButtons[i] != null)
                    {
                        AidItemType capturedType = (AidItemType)i;
                        itemButtons[i].onClick.AddListener(() =>
                        {
                            if (_playerCombat != null) _playerCombat.TryUseItem(capturedType);
                        });
                    }
                }
            }

            RefreshPlayerHUD();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H) && controlsHelpPanel != null)
            {
                controlsHelpPanel.SetActive(!controlsHelpPanel.activeSelf);
            }

            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.deltaTime;
                if (_bannerTimer <= 0f && bannerPanel != null)
                {
                    bannerPanel.SetActive(false);
                }
            }

            UpdateTrailingBars();
            UpdateBossBar();
            UpdateBuffsAndSlotTimers();
            UpdateVignette();
        }

        private void UpdateTrailingBars()
        {
            if (healthTrailRect != null && Mathf.Abs(_playerHpTrail - _playerHpTarget) > 0.002f)
            {
                _playerHpTrail = Mathf.Lerp(_playerHpTrail, _playerHpTarget, Time.deltaTime * 4.5f);
                healthTrailRect.anchorMin = Vector2.zero;
                healthTrailRect.anchorMax = new Vector2(_playerHpTrail, 1f);
                healthTrailRect.offsetMin = Vector2.zero;
                healthTrailRect.offsetMax = Vector2.zero;
            }

            if (bossHealthTrailRect != null && Mathf.Abs(_bossHpTrail - _bossHpTarget) > 0.002f)
            {
                _bossHpTrail = Mathf.Lerp(_bossHpTrail, _bossHpTarget, Time.deltaTime * 4.5f);
                bossHealthTrailRect.anchorMin = Vector2.zero;
                bossHealthTrailRect.anchorMax = new Vector2(_bossHpTrail, 1f);
                bossHealthTrailRect.offsetMin = Vector2.zero;
                bossHealthTrailRect.offsetMax = Vector2.zero;
            }
        }

        public void FlashVignette(Color color, float peakAlpha, float duration)
        {
            _vignetteColor = color;
            _vignetteAlpha = Mathf.Clamp01(peakAlpha);
            _vignetteDuration = Mathf.Max(0.1f, duration);
            _vignetteTimer = _vignetteDuration;
        }

        private void UpdateVignette()
        {
            if (vignetteImage == null) return;

            float alpha = 0f;
            Color col = _vignetteColor;

            if (_vignetteTimer > 0f)
            {
                _vignetteTimer -= Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_vignetteTimer / _vignetteDuration);
                alpha = _vignetteAlpha * t;
            }
            else if (_playerStats != null && _playerStats.IsAlive &&
                     GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Playing)
            {
                float hpRatio = _playerStats.maxHealth > 0f ? (_playerStats.currentHealth / _playerStats.maxHealth) : 1f;
                if (hpRatio <= 0.30f)
                {
                    col = new Color(0.85f, 0.08f, 0.08f);
                    alpha = (0.14f + Mathf.Sin(Time.time * 5.5f) * 0.08f);
                }
            }

            col.a = alpha;
            vignetteImage.color = col;
        }

        public void RefreshPlayerHUD()
        {
            if (_playerStats == null) return;

            _playerHpTarget = _playerStats.maxHealth > 0f ? Mathf.Clamp01(_playerStats.currentHealth / _playerStats.maxHealth) : 0f;
            if (_playerHpTrail < _playerHpTarget) _playerHpTrail = _playerHpTarget;

            if (healthFillRect != null)
            {
                healthFillRect.anchorMin = Vector2.zero;
                healthFillRect.anchorMax = new Vector2(_playerHpTarget, 1f);
                healthFillRect.offsetMin = Vector2.zero;
                healthFillRect.offsetMax = Vector2.zero;
            }

            if (healthText != null)
            {
                healthText.text = Mathf.CeilToInt(_playerStats.currentHealth) + " / " + Mathf.CeilToInt(_playerStats.maxHealth) + " HP";
            }

            if (livesText != null)
            {
                livesText.text = "Lives: " + _playerStats.currentLives + " / " + _playerStats.maxLives;
            }

            if (lifeIcons != null)
            {
                for (int i = 0; i < lifeIcons.Length; i++)
                {
                    if (lifeIcons[i] != null)
                    {
                        lifeIcons[i].color = (i < _playerStats.currentLives)
                            ? new Color(0.98f, 0.24f, 0.32f)
                            : new Color(0.22f, 0.22f, 0.25f, 0.45f);
                    }
                }
            }

            if (stageText != null && GameManager.Instance != null)
            {
                StageData stage = GameManager.Instance.CurrentStageData;
                stageText.text = stage != null ? stage.stageTitle : "Stage 1";
            }

            if (statsText != null)
            {
                int atkBonus = Mathf.RoundToInt(_playerStats.stageBonusDamage);
                int defPct = Mathf.RoundToInt(_playerStats.GetTotalDamageReduction() * 100f);
                statsText.text = "ATK +" + atkBonus + "  |  Armor " + defPct + "%";
            }

            if (itemCountTexts != null)
            {
                for (int i = 0; i < itemCountTexts.Length && i < 5; i++)
                {
                    AidItemType type = (AidItemType)i;
                    int count = _playerStats.GetItemCount(type);
                    if (itemCountTexts[i] != null)
                    {
                        itemCountTexts[i].text = "[" + (i + 1) + "] " + AidItemData.GetShortLabel(type) + "\nx" + count;
                    }
                    if (itemSlotHighlights != null && i < itemSlotHighlights.Length && itemSlotHighlights[i] != null)
                    {
                        Color c = AidItemData.GetColor(type);
                        itemSlotHighlights[i].color = count > 0 ? c : new Color(c.r * 0.30f, c.g * 0.30f, c.b * 0.30f, 0.55f);
                    }
                }
            }
        }

        private void UpdateBuffsAndSlotTimers()
        {
            if (_playerStats == null) return;

            if (buffsText != null)
            {
                string msg = "";
                if (_playerStats.IsShieldActive)
                {
                    msg += "Shield: " + _playerStats.ShieldTimeRemaining.ToString("F1") + "s  ";
                }
                if (_playerStats.IsStrengthActive)
                {
                    msg += "Power: " + _playerStats.StrengthTimeRemaining.ToString("F1") + "s  ";
                }
                PlayerController pc = _playerStats.GetComponent<PlayerController>();
                if (pc != null && pc.IsCombatFlying)
                {
                    msg += "FLYING!";
                }
                buffsText.text = msg;
            }

            if (itemTimerFillRects != null)
            {
                SetSlotTimerFill(1, _playerStats.IsShieldActive ? (_playerStats.ShieldTimeRemaining / _playerStats.shieldDuration) : 0f);
                SetSlotTimerFill(2, _playerStats.IsStrengthActive ? (_playerStats.StrengthTimeRemaining / _playerStats.strengthDuration) : 0f);
                PlayerController pc = _playerStats.GetComponent<PlayerController>();
                SetSlotTimerFill(4, (pc != null && pc.IsCombatFlying) ? 1f : 0f);
            }
        }

        private void SetSlotTimerFill(int index, float ratio)
        {
            if (itemTimerFillRects == null || index >= itemTimerFillRects.Length || itemTimerFillRects[index] == null) return;
            RectTransform rt = itemTimerFillRects[index];
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 0.16f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public void SetActiveBoss(BossEnemy boss)
        {
            _activeBoss = boss;
            if (bossPanel != null)
            {
                bossPanel.SetActive(_activeBoss != null && _activeBoss.IsAlive);
            }
            UpdateBossBar();
        }

        private void UpdateBossBar()
        {
            if (bossPanel == null) return;

            if (_activeBoss == null || !_activeBoss.IsAlive)
            {
                if (bossPanel.activeSelf) bossPanel.SetActive(false);
                return;
            }

            if (!bossPanel.activeSelf) bossPanel.SetActive(true);

            if (bossNameText != null)
            {
                bossNameText.text = _activeBoss.enemyName;
            }

            _bossHpTarget = _activeBoss.MaxHealth > 0f ? Mathf.Clamp01(_activeBoss.CurrentHealth / _activeBoss.MaxHealth) : 0f;
            if (_bossHpTrail < _bossHpTarget) _bossHpTrail = _bossHpTarget;

            if (bossHealthFillRect != null)
            {
                bossHealthFillRect.anchorMin = Vector2.zero;
                bossHealthFillRect.anchorMax = new Vector2(_bossHpTarget, 1f);
                bossHealthFillRect.offsetMin = Vector2.zero;
                bossHealthFillRect.offsetMax = Vector2.zero;
            }

            if (bossHealthText != null)
            {
                bossHealthText.text = Mathf.CeilToInt(_activeBoss.CurrentHealth) + " / " + Mathf.CeilToInt(_activeBoss.MaxHealth);
            }
        }

        public void ShowMainMenu(bool show)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(show);
        }

        public void ShowBanner(string message, Color color, float duration = 3.2f)
        {
            if (bannerPanel == null || bannerText == null) return;
            bannerPanel.SetActive(true);
            bannerText.text = message;
            bannerText.color = color;
            _bannerTimer = duration;
        }

        public void ShowGameOver(bool show)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(show);
        }

        public void ShowWinScreen(bool show, float totalSeconds = 0f, int enemiesDefeated = 0)
        {
            if (winPanel != null) winPanel.SetActive(show);
            if (show && winStatsText != null)
            {
                int mins = Mathf.FloorToInt(totalSeconds / 60f);
                int secs = Mathf.FloorToInt(totalSeconds % 60f);
                winStatsText.text = "Time: " + mins.ToString("00") + ":" + secs.ToString("00") +
                                    "  |  Enemies Defeated: " + enemiesDefeated +
                                    "\nRemaining Lives: " + (_playerStats != null ? _playerStats.currentLives : 0);
            }
        }

        private void OnStartGameClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGameFromMainMenu();
            }
        }

        private void OnRestartClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartFullGameFromStage1();
            }
        }

        private static Sprite CreateRuntimeVignetteSprite()
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((dist - 0.55f) / 0.65f);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
