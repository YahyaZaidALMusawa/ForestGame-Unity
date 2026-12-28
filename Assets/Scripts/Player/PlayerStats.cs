using System;
using ForestGame.Combat;
using ForestGame.Managers;
using UnityEngine;

namespace ForestGame.Player
{
    public class PlayerStats : MonoBehaviour, IDamageable
    {
        [Header("Health & Lives")]
        public float baseMaxHealth = 120f;
        public float maxHealth = 120f;
        public float currentHealth = 120f;
        public int maxLives = 3;
        public int currentLives = 3;

        [Header("Combat Progression")]
        public float stageBonusDamage = 0f;
        public float stageDefenseReduction = 0f;

        [Header("Aid Item Settings")]
        public float appleHealAmount = 50f;
        public float shieldDuration = 10f;
        public float shieldDamageReduction = 0.50f;
        public float strengthDuration = 12f;
        public float strengthDamageMultiplier = 1.60f;

        [Header("Visual Indicators")]
        public GameObject shieldVisual;
        public GameObject strengthAuraVisual;
        public GameObject swordFlameGlow;
        public Renderer[] bodyRenderers;

        private int[] _itemCounts = new int[5];
        private float _shieldTimer;
        private float _strengthTimer;
        private float _invulnerableTimer;
        private float _damageFlashTimer;
        private bool _isDodgeInvulnerable;
        private bool _isFlightInvulnerable;
        private Color[] _originalColors;

        public bool IsAlive { get { return currentHealth > 0f; } }
        public bool IsShieldActive { get { return _shieldTimer > 0f; } }
        public bool IsStrengthActive { get { return _strengthTimer > 0f; } }
        public float ShieldTimeRemaining { get { return _shieldTimer; } }
        public float StrengthTimeRemaining { get { return _strengthTimer; } }

        public bool IsInvulnerable
        {
            get { return _invulnerableTimer > 0f || _isDodgeInvulnerable || _isFlightInvulnerable; }
        }

        public event Action OnStatsChanged;

        private void Awake()
        {
            if (bodyRenderers != null && bodyRenderers.Length > 0)
            {
                _originalColors = new Color[bodyRenderers.Length];
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    if (bodyRenderers[i] != null && bodyRenderers[i].material != null)
                    {
                        _originalColors[i] = bodyRenderers[i].material.color;
                    }
                }
            }
            ResetForFullGameRestart();
        }

        private void Update()
        {
            bool changed = false;

            if (_shieldTimer > 0f)
            {
                _shieldTimer = Mathf.Max(0f, _shieldTimer - Time.deltaTime);
                changed = true;
            }

            if (_strengthTimer > 0f)
            {
                _strengthTimer = Mathf.Max(0f, _strengthTimer - Time.deltaTime);
                changed = true;
            }

            if (_invulnerableTimer > 0f)
            {
                _invulnerableTimer = Mathf.Max(0f, _invulnerableTimer - Time.deltaTime);
            }

            if (_damageFlashTimer > 0f)
            {
                _damageFlashTimer -= Time.deltaTime;
                if (_damageFlashTimer <= 0f) RestoreBodyColors();
            }

            if (shieldVisual != null)
            {
                if (shieldVisual.activeSelf != IsShieldActive) shieldVisual.SetActive(IsShieldActive);
                if (IsShieldActive)
                {
                    shieldVisual.transform.Rotate(Vector3.up, 70f * Time.deltaTime);
                    float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
                    shieldVisual.transform.localScale = new Vector3(2.2f * pulse, 2.3f * pulse, 2.2f * pulse);
                }
            }

            if (strengthAuraVisual != null)
            {
                if (strengthAuraVisual.activeSelf != IsStrengthActive) strengthAuraVisual.SetActive(IsStrengthActive);
                if (IsStrengthActive)
                {
                    strengthAuraVisual.transform.Rotate(Vector3.up, -120f * Time.deltaTime);
                }
            }

            if (swordFlameGlow != null && swordFlameGlow.activeSelf != IsStrengthActive)
            {
                swordFlameGlow.SetActive(IsStrengthActive);
            }

            if (changed && OnStatsChanged != null)
            {
                OnStatsChanged.Invoke();
            }
        }

        public void SetDodgeInvulnerable(bool active)
        {
            _isDodgeInvulnerable = active;
        }

        public void SetFlightInvulnerable(bool active)
        {
            _isFlightInvulnerable = active;
        }

        public void GrantSpawnInvulnerability(float seconds)
        {
            _invulnerableTimer = Mathf.Max(_invulnerableTimer, seconds);
        }

        public float GetAttackDamageMultiplier()
        {
            return IsStrengthActive ? strengthDamageMultiplier : 1f;
        }

        public float GetTotalDamageReduction()
        {
            float total = stageDefenseReduction;
            if (IsShieldActive) total += shieldDamageReduction;
            return Mathf.Clamp(total, 0f, 0.85f);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Playing) return;

            if (IsInvulnerable)
            {
                VfxFactory.SpawnBurst(transform.position + Vector3.up * 1.1f, Color.cyan, 8, 3.5f, 0.16f, 0.25f);
                FloatingDamageNumber.Spawn(transform.position + Vector3.up * 2.2f, "EVADED!", Color.cyan, 0.85f);
                return;
            }

            float reduction = GetTotalDamageReduction();
            float finalDamage = Mathf.Max(1f, info.amount * (1f - reduction));
            currentHealth = Mathf.Max(0f, currentHealth - finalDamage);

            _damageFlashTimer = 0.16f;
            FlashBodyColor(new Color(1f, 0.22f, 0.22f));

            VfxFactory.SpawnCombatSparks(transform.position + Vector3.up * 1.0f, transform.position - info.sourcePosition, new Color(1f, 0.22f, 0.22f), 14);
            FloatingDamageNumber.Spawn(transform.position + Vector3.up * 2.3f, "-" + Mathf.RoundToInt(finalDamage), new Color(1f, 0.25f, 0.25f), 1.05f);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.FlashScreenVignette(new Color(0.95f, 0.08f, 0.08f), 0.55f, 0.35f);
                GameManager.Instance.TriggerHitStop(0.03f);
            }

            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null && info.knockbackForce > 0f)
            {
                Vector3 pushDir = transform.position - info.sourcePosition;
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude > 0.001f)
                {
                    controller.ApplyExternalKnockback(pushDir.normalized * info.knockbackForce);
                }
            }

            if (ThirdPersonCamera.Instance != null)
            {
                ThirdPersonCamera.Instance.Shake(0.28f, 0.22f);
            }

            if (OnStatsChanged != null) OnStatsChanged.Invoke();

            if (currentHealth <= 0f)
            {
                HandleDeath();
            }
        }

        private void FlashBodyColor(Color c)
        {
            if (bodyRenderers == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] != null && bodyRenderers[i].material != null)
                {
                    bodyRenderers[i].material.color = c;
                }
            }
        }

        private void RestoreBodyColors()
        {
            if (bodyRenderers == null || _originalColors == null) return;
            for (int i = 0; i < bodyRenderers.Length && i < _originalColors.Length; i++)
            {
                if (bodyRenderers[i] != null && bodyRenderers[i].material != null)
                {
                    bodyRenderers[i].material.color = _originalColors[i];
                }
            }
        }

        private void HandleDeath()
        {
            currentLives = Mathf.Max(0, currentLives - 1);
            if (OnStatsChanged != null) OnStatsChanged.Invoke();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerDied();
            }
        }

        public void RestoreFullHealth()
        {
            currentHealth = maxHealth;
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
        }

        public void ApplyStageUpgrade(StageData completedStageData)
        {
            if (completedStageData != null)
            {
                maxHealth += completedStageData.maxHealthBonus;
                stageBonusDamage += completedStageData.attackDamageBonus;
                stageDefenseReduction = Mathf.Clamp(stageDefenseReduction + completedStageData.defenseReductionBonus, 0f, 0.50f);
            }
            else
            {
                maxHealth += 30f;
                stageBonusDamage += 8f;
                stageDefenseReduction = Mathf.Clamp(stageDefenseReduction + 0.08f, 0f, 0.50f);
            }

            currentHealth = maxHealth;
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
        }

        public void ResetForFullGameRestart()
        {
            maxHealth = baseMaxHealth;
            currentHealth = maxHealth;
            currentLives = maxLives;
            stageBonusDamage = 0f;
            stageDefenseReduction = 0f;
            _shieldTimer = 0f;
            _strengthTimer = 0f;
            _invulnerableTimer = 1f;
            _damageFlashTimer = 0f;
            _isDodgeInvulnerable = false;
            _isFlightInvulnerable = false;
            RestoreBodyColors();

            for (int i = 0; i < _itemCounts.Length; i++)
            {
                _itemCounts[i] = 0;
            }
            _itemCounts[(int)AidItemType.Apple] = 1;

            if (shieldVisual != null) shieldVisual.SetActive(false);
            if (strengthAuraVisual != null) strengthAuraVisual.SetActive(false);
            if (swordFlameGlow != null) swordFlameGlow.SetActive(false);
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
        }

        public void AddItem(AidItemType type, int count)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= _itemCounts.Length) return;
            _itemCounts[idx] += Mathf.Max(1, count);
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
        }

        public int GetItemCount(AidItemType type)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= _itemCounts.Length) return 0;
            return _itemCounts[idx];
        }

        public bool ConsumeItem(AidItemType type)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= _itemCounts.Length) return false;
            if (_itemCounts[idx] <= 0) return false;

            _itemCounts[idx]--;
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
            return true;
        }

        public void Heal(float amount)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            FloatingDamageNumber.Spawn(transform.position + Vector3.up * 2.3f, "+" + Mathf.RoundToInt(amount), new Color(0.25f, 1f, 0.42f), 1.05f);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.FlashScreenVignette(new Color(0.15f, 0.95f, 0.35f), 0.38f, 0.4f);
            }
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
        }

        public void ActivateShieldBuff()
        {
            _shieldTimer = shieldDuration;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.FlashScreenVignette(new Color(0.2f, 0.72f, 1f), 0.28f, 0.35f);
            }
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
        }

        public void ActivateStrengthBuff()
        {
            _strengthTimer = strengthDuration;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.FlashScreenVignette(new Color(1f, 0.55f, 0.12f), 0.28f, 0.35f);
            }
            if (OnStatsChanged != null) OnStatsChanged.Invoke();
        }
    }
}
