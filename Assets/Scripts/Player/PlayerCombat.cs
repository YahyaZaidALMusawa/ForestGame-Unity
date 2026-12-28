using System.Collections.Generic;
using ForestGame.Combat;
using ForestGame.Enemies;
using ForestGame.Managers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ForestGame.Player
{
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Sword (Left Click)")]
        public float swordBaseDamage = 26f;
        public float swordRange = 3.5f;
        public float swordArcAngle = 125f;
        public float swordCooldown = 0.32f;
        public float swordKnockback = 6.5f;

        [Header("Whip (Right Click)")]
        public float whipBaseDamage = 19f;
        public float whipRange = 7.8f;
        public float whipRadius = 1.6f;
        public float whipCooldown = 0.52f;
        public float whipKnockback = 4.5f;

        [Header("Smoke Bomb (Key 4)")]
        public float smokeBombRadius = 9f;
        public float smokeConfusionDuration = 5.0f;

        [Header("Visual Pivots & Trails")]
        public Transform rightArmPivot;
        public Transform leftArmPivot;
        public Transform swordPivot;
        public Transform whipPivot;
        public TrailRenderer swordTrail;

        private PlayerStats _stats;
        private PlayerController _controller;
        private float _swordTimer;
        private float _whipTimer;
        private float _swordAnimTimer;
        private float _whipAnimTimer;
        private int _comboSwingToggle = 1;

        public bool IsSwordSwinging { get { return _swordAnimTimer > 0f; } }
        public bool IsWhipSwinging { get { return _whipAnimTimer > 0f; } }

        private void Awake()
        {
            _stats = GetComponent<PlayerStats>();
            _controller = GetComponent<PlayerController>();
            if (swordTrail != null) swordTrail.emitting = false;
        }

        private void Update()
        {
            if (_swordTimer > 0f) _swordTimer -= Time.deltaTime;
            if (_whipTimer > 0f) _whipTimer -= Time.deltaTime;

            UpdateWeaponAnimations();

            if (_controller.IsControlLocked) return;

            bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!pointerOverUI && Input.GetMouseButtonDown(0) && _swordTimer <= 0f)
            {
                PerformSwordAttack();
            }
            else if (!pointerOverUI && Input.GetMouseButtonDown(1) && _whipTimer <= 0f)
            {
                PerformWhipAttack();
            }

            HandleAidItemKeys();
        }

        private void UpdateWeaponAnimations()
        {
            if (_swordAnimTimer > 0f)
            {
                _swordAnimTimer -= Time.deltaTime;
                float progress = 1f - Mathf.Clamp01(_swordAnimTimer / 0.24f);
                float startY = -85f * _comboSwingToggle;
                float endY = 90f * _comboSwingToggle;
                float swingY = Mathf.Lerp(startY, endY, progress);

                if (rightArmPivot != null)
                {
                    rightArmPivot.localRotation = Quaternion.Euler(-48f, swingY * 0.7f, -25f * _comboSwingToggle);
                }
                if (swordPivot != null)
                {
                    swordPivot.localRotation = Quaternion.Euler(25f, swingY * 0.45f, -35f * _comboSwingToggle);
                }
                if (swordTrail != null)
                {
                    swordTrail.emitting = true;
                }
            }
            else
            {
                if (swordTrail != null && swordTrail.emitting) swordTrail.emitting = false;
                if (swordPivot != null)
                {
                    swordPivot.localRotation = Quaternion.Slerp(swordPivot.localRotation, Quaternion.identity, Time.deltaTime * 14f);
                }
            }

            if (_whipAnimTimer > 0f)
            {
                _whipAnimTimer -= Time.deltaTime;
                float progress = 1f - Mathf.Clamp01(_whipAnimTimer / 0.26f);
                float swingAngle = Mathf.Lerp(70f, -75f, progress);
                if (leftArmPivot != null)
                {
                    leftArmPivot.localRotation = Quaternion.Euler(-55f, swingAngle * 0.5f, 20f);
                }
                if (whipPivot != null)
                {
                    whipPivot.localRotation = Quaternion.Euler(0f, swingAngle, 0f);
                }
            }
            else if (whipPivot != null)
            {
                whipPivot.localRotation = Quaternion.Slerp(whipPivot.localRotation, Quaternion.identity, Time.deltaTime * 14f);
            }
        }

        private void PerformSwordAttack()
        {
            _swordTimer = swordCooldown;
            _swordAnimTimer = 0.24f;
            _comboSwingToggle *= -1;

            float dmg = (swordBaseDamage + _stats.stageBonusDamage) * _stats.GetAttackDamageMultiplier();
            Color slashColor = _stats.IsStrengthActive ? new Color(1f, 0.55f, 0.1f) : new Color(0.82f, 0.95f, 1f);

            VfxFactory.SpawnSlashArc(
                transform.position + Vector3.up * 1.15f + transform.forward * 1.55f,
                transform.rotation * Quaternion.Euler(0f, 0f, 12f * _comboSwingToggle),
                slashColor,
                2.8f,
                0.18f
            );

            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 1f, swordRange);
            HashSet<IDamageable> damaged = new HashSet<IDamageable>();
            bool hitAny = false;

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].CompareTag("Player")) continue;

                IDamageable target = hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || damaged.Contains(target)) continue;

                Vector3 toTarget = hits[i].transform.position - transform.position;
                toTarget.y = 0f;
                float angle = Vector3.Angle(transform.forward, toTarget);
                if (angle <= swordArcAngle * 0.5f || toTarget.magnitude < 1.35f)
                {
                    damaged.Add(target);
                    target.TakeDamage(new DamageInfo(dmg, transform.position, swordKnockback, WeaponType.Sword, gameObject));
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                if (ThirdPersonCamera.Instance != null) ThirdPersonCamera.Instance.Shake(0.10f, 0.11f);
                if (GameManager.Instance != null) GameManager.Instance.TriggerHitStop(_stats.IsStrengthActive ? 0.048f : 0.035f);
            }
        }

        private void PerformWhipAttack()
        {
            _whipTimer = whipCooldown;
            _whipAnimTimer = 0.26f;

            float dmg = (whipBaseDamage + _stats.stageBonusDamage * 0.85f) * _stats.GetAttackDamageMultiplier();
            Vector3 startPos = transform.position + Vector3.up * 1.15f + transform.right * -0.45f;
            Vector3 endPos = transform.position + Vector3.up * 1.15f + transform.forward * whipRange;

            Color whipColor = _stats.IsStrengthActive ? new Color(1f, 0.42f, 0.12f) : new Color(0.95f, 0.80f, 0.26f);
            VfxFactory.SpawnWhipLine(startPos, endPos, whipColor, 0.22f);

            Vector3 p1 = transform.position + Vector3.up * 1f + transform.forward * 1.0f;
            Vector3 p2 = transform.position + Vector3.up * 1f + transform.forward * whipRange;
            Collider[] hits = Physics.OverlapCapsule(p1, p2, whipRadius);
            HashSet<IDamageable> damaged = new HashSet<IDamageable>();
            bool hitAny = false;

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].CompareTag("Player")) continue;

                IDamageable target = hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || damaged.Contains(target)) continue;

                damaged.Add(target);
                target.TakeDamage(new DamageInfo(dmg, transform.position, whipKnockback, WeaponType.Whip, gameObject));
                hitAny = true;
            }

            if (hitAny)
            {
                if (ThirdPersonCamera.Instance != null) ThirdPersonCamera.Instance.Shake(0.08f, 0.10f);
                if (GameManager.Instance != null) GameManager.Instance.TriggerHitStop(0.032f);
            }
        }

        private void HandleAidItemKeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) TryUseItem(AidItemType.Apple);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) TryUseItem(AidItemType.Shield);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) TryUseItem(AidItemType.StrengthPotion);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) TryUseItem(AidItemType.SmokeBomb);
            else if (Input.GetKeyDown(KeyCode.Alpha5)) TryUseItem(AidItemType.FlightTool);
        }

        public void TryUseItem(AidItemType type)
        {
            if (_stats.GetItemCount(type) <= 0)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ShowBanner("No " + Items.AidItemData.GetShortLabel(type) + " left!", new Color(1f, 0.55f, 0.45f));
                }
                return;
            }

            switch (type)
            {
                case AidItemType.Apple:
                    if (_stats.currentHealth >= _stats.maxHealth)
                    {
                        if (GameManager.Instance != null) GameManager.Instance.ShowBanner("Health is already full!", Color.green);
                        return;
                    }
                    if (_stats.ConsumeItem(type))
                    {
                        _stats.Heal(_stats.appleHealAmount);
                        VfxFactory.SpawnBurst(transform.position + Vector3.up * 1.1f, new Color(0.2f, 0.95f, 0.35f), 18, 4.8f, 0.22f, 0.5f);
                        if (GameManager.Instance != null) GameManager.Instance.ShowBanner("Apple used: +" + _stats.appleHealAmount + " HP", Color.green);
                    }
                    break;

                case AidItemType.Shield:
                    if (_stats.ConsumeItem(type))
                    {
                        _stats.ActivateShieldBuff();
                        VfxFactory.SpawnBurst(transform.position + Vector3.up * 1f, new Color(0.2f, 0.7f, 1f), 18, 4.8f, 0.22f, 0.5f);
                        if (GameManager.Instance != null) GameManager.Instance.ShowBanner("Shield Active: Damage Reduced!", new Color(0.3f, 0.8f, 1f));
                    }
                    break;

                case AidItemType.StrengthPotion:
                    if (_stats.ConsumeItem(type))
                    {
                        _stats.ActivateStrengthBuff();
                        VfxFactory.SpawnBurst(transform.position + Vector3.up * 1f, new Color(1f, 0.55f, 0.12f), 20, 5.2f, 0.24f, 0.5f);
                        if (GameManager.Instance != null) GameManager.Instance.ShowBanner("Power Potion Active: +60% Attack!", new Color(1f, 0.65f, 0.2f));
                    }
                    break;

                case AidItemType.SmokeBomb:
                    if (_stats.ConsumeItem(type))
                    {
                        VfxFactory.SpawnSmokeCloud(transform.position, smokeBombRadius, smokeConfusionDuration);
                        Collider[] hits = Physics.OverlapSphere(transform.position, smokeBombRadius);
                        int stunnedCount = 0;
                        HashSet<EnemyBase> affected = new HashSet<EnemyBase>();

                        for (int i = 0; i < hits.Length; i++)
                        {
                            EnemyBase enemy = hits[i].GetComponentInParent<EnemyBase>();
                            if (enemy != null && enemy.IsAlive && !affected.Contains(enemy))
                            {
                                affected.Add(enemy);
                                enemy.ApplySmokeConfusion(smokeConfusionDuration);
                                stunnedCount++;
                            }
                        }

                        if (GameManager.Instance != null)
                        {
                            GameManager.Instance.ShowBanner("Smoke Bomb! " + stunnedCount + " enemies confused!", new Color(0.8f, 0.85f, 0.9f));
                        }
                    }
                    break;

                case AidItemType.FlightTool:
                    if (_controller.IsCombatFlying) return;
                    if (_stats.ConsumeItem(type))
                    {
                        _controller.ActivateCombatFlight();
                        if (GameManager.Instance != null) GameManager.Instance.ShowBanner("Combat Wings Active! Evade & Fly!", new Color(1f, 0.88f, 0.28f));
                    }
                    break;
            }
        }
    }
}
