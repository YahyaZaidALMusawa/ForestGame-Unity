using ForestGame.Combat;
using ForestGame.Managers;
using ForestGame.Player;
using UnityEngine;

namespace ForestGame.Enemies
{
    public class BossEnemy : EnemyBase
    {
        [Header("Boss Settings")]
        public BossArchetype archetype = BossArchetype.Stage1Guardian;
        public Transform coreVisual;

        private int _attackStepIndex = 0;
        private int _comboRemaining = 0;
        private Vector3 _dashDir;
        private bool _activeHitApplied;
        private float _activeAttackType;
        private Vector3 _coreBaseScale = Vector3.one;

        protected override void Awake()
        {
            base.Awake();
            isBoss = true;
            if (coreVisual != null) _coreBaseScale = coreVisual.localScale;
        }

        protected override void Update()
        {
            base.Update();
            if (coreVisual != null && IsAlive)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.14f;
                coreVisual.localScale = _coreBaseScale * pulse;
            }
        }

        protected override void OnPlayerDetected()
        {
            base.OnPlayerDetected();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetActiveBoss(this);
            }
        }

        public override void TakeDamage(DamageInfo info)
        {
            base.TakeDamage(info);
            if (GameManager.Instance != null && IsAlive)
            {
                GameManager.Instance.SetActiveBoss(this);
            }
        }

        protected override void ExecuteAttack()
        {
            _activeHitApplied = false;
            Vector3 toPlayer = _playerTransform != null ? (_playerTransform.position - transform.position) : transform.forward;
            toPlayer.y = 0f;
            _dashDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;

            switch (archetype)
            {
                case BossArchetype.Stage1Guardian:
                    _activeAttackType = 0;
                    _stateTimer = 0.28f;
                    VfxFactory.SpawnSlashArc(transform.position + Vector3.up * 1.4f + _dashDir * 1.6f, Quaternion.LookRotation(_dashDir), new Color(1f, 0.3f, 0.2f), 3.3f, 0.22f);
                    break;

                case BossArchetype.Stage2IronBrute:
                    if (_attackStepIndex % 2 == 0)
                    {
                        _activeAttackType = 0;
                        _stateTimer = 0.32f;
                        VfxFactory.SpawnSlashArc(transform.position + Vector3.up * 1.5f + _dashDir * 1.8f, Quaternion.LookRotation(_dashDir), new Color(1f, 0.5f, 0.15f), 3.8f, 0.25f);
                    }
                    else
                    {
                        _activeAttackType = 1;
                        _stateTimer = 0.35f;
                        PerformGroundSlam(6.4f, attackDamage * 1.25f, new Color(0.95f, 0.45f, 0.1f));
                    }
                    break;

                case BossArchetype.Stage3ShadowStalker:
                    _activeAttackType = 0;
                    _stateTimer = 0.18f;
                    if (_comboRemaining <= 0)
                    {
                        _comboRemaining = 2;
                    }
                    VfxFactory.SpawnSlashArc(transform.position + Vector3.up * 1.3f + _dashDir * 1.5f, Quaternion.LookRotation(_dashDir), new Color(0.8f, 0.25f, 1f), 3.2f, 0.16f);
                    break;

                case BossArchetype.Stage4FinalOverlord:
                    int cycle = _attackStepIndex % 3;
                    if (cycle == 0)
                    {
                        _activeAttackType = 0;
                        _stateTimer = 0.22f;
                        if (_comboRemaining <= 0) _comboRemaining = 1;
                        VfxFactory.SpawnSlashArc(transform.position + Vector3.up * 1.6f + _dashDir * 2f, Quaternion.LookRotation(_dashDir), new Color(1f, 0.15f, 0.45f), 4.2f, 0.22f);
                    }
                    else if (cycle == 1)
                    {
                        _activeAttackType = 1;
                        _stateTimer = 0.4f;
                        PerformGroundSlam(8.0f, attackDamage * 1.3f, new Color(0.95f, 0.15f, 0.45f));
                    }
                    else
                    {
                        _activeAttackType = 2;
                        _stateTimer = 0.3f;
                        FireProjectileVolley(3, 22f, attackDamage * 0.85f);
                    }
                    break;
            }

            if (_comboRemaining <= 0)
            {
                _attackStepIndex++;
            }
        }

        protected override void UpdateAttack()
        {
            if (rightArmPivot != null)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(80f, 0f, 0f), Time.deltaTime * 28f);
            }

            if (_activeAttackType == 0)
            {
                float speed = archetype == BossArchetype.Stage3ShadowStalker ? 24f : 17f;
                transform.position += _dashDir * (speed * Time.deltaTime);

                if (!_activeHitApplied && _playerTransform != null && FlatDistance(transform.position, _playerTransform.position) <= attackRange + 0.9f)
                {
                    _activeHitApplied = true;
                    TryDealMeleeDamageToPlayer(attackRange + 1.1f, attackDamage, knockbackForce);
                }
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                if (_comboRemaining > 0 && _playerTransform != null)
                {
                    _comboRemaining--;
                    _state = EnemyAIState.Windup;
                    _stateTimer = 0.12f;
                    return;
                }

                _cooldownTimer = attackCooldown;
                _state = EnemyAIState.Recover;
                _stateTimer = 0.1f;
            }
        }

        private void PerformGroundSlam(float radius, float damage, Color ringColor)
        {
            VfxFactory.SpawnExpandingRing(transform.position, ringColor, radius * 1.95f, 0.46f);
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.5f, ringColor, 28, 7.5f, 0.30f, 0.55f);

            if (ThirdPersonCamera.Instance != null)
            {
                ThirdPersonCamera.Instance.Shake(0.38f, 0.28f);
            }

            TryDealMeleeDamageToPlayer(radius, damage, knockbackForce * 1.45f);
        }

        private void FireProjectileVolley(int count, float spreadAngle, float damage)
        {
            Vector3 origin = transform.position + Vector3.up * 1.6f;
            Vector3 baseDir = _dashDir;

            for (int i = 0; i < count; i++)
            {
                float offsetAngle = (i - (count - 1) * 0.5f) * spreadAngle;
                Vector3 dir = Quaternion.Euler(0f, offsetAngle, 0f) * baseDir;

                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = "BossDarkOrb";
                orb.transform.position = origin + dir * 1.4f;
                orb.transform.localScale = Vector3.one * 0.72f;

                SphereCollider col = orb.GetComponent<SphereCollider>();
                if (col != null) col.isTrigger = true;

                Renderer rend = orb.GetComponent<Renderer>();
                if (rend != null)
                {
                    Material mat = new Material(Shader.Find("Standard"));
                    mat.color = new Color(0.95f, 0.15f, 0.45f);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(1f, 0.18f, 0.5f) * 2.0f);
                    rend.sharedMaterial = mat;
                }

                Projectile proj = orb.AddComponent<Projectile>();
                proj.Initialize(dir, 17f, damage, 3.5f, gameObject);
            }
        }

        protected override void Die()
        {
            base.Die();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBossDefeated(this);
            }
        }
    }
}
