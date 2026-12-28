using ForestGame.Combat;
using ForestGame.Managers;
using UnityEngine;

namespace ForestGame.Enemies
{
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Identity & Stage")]
        public string enemyName = "Forest Beast";
        public int stageNumber = 1;
        public bool isBoss = false;

        [Header("Stats")]
        public float maxHealth = 70f;
        public float moveSpeed = 5.2f;
        public float detectionRange = 16f;
        public float attackRange = 2.6f;
        public float attackDamage = 14f;
        public float attackCooldown = 1.15f;
        public float windupDuration = 0.30f;
        public float knockbackForce = 4.5f;

        [Header("Articulated Rig References")]
        public EnemyHealthBarUI healthBar;
        public Transform visualModel;
        public Transform leftArmPivot;
        public Transform rightArmPivot;
        public Transform weaponPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform auraRingVisual;
        public GameObject confusedVisual;
        public Renderer[] bodyRenderers;

        protected float _currentHealth;
        protected EnemyAIState _state = EnemyAIState.Idle;
        protected Transform _playerTransform;
        protected float _stateTimer;
        protected float _cooldownTimer;
        protected float _confusionTimer;
        protected float _deathTimer;
        protected float _hitFlashTimer;
        protected float _walkCycle;

        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector3 _initialScale;
        private Collider[] _colliders;
        private Color[] _originalColors;

        public bool IsAlive { get { return _state != EnemyAIState.Dead && _currentHealth > 0f; } }
        public float CurrentHealth { get { return _currentHealth; } }
        public float MaxHealth { get { return maxHealth; } }

        protected virtual void Awake()
        {
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            _initialScale = transform.localScale;
            _colliders = GetComponentsInChildren<Collider>();

            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                bodyRenderers = GetComponentsInChildren<Renderer>();
            }
            CacheOriginalColors();

            if (confusedVisual != null) confusedVisual.SetActive(false);
            _currentHealth = maxHealth;
        }

        protected virtual void Start()
        {
            FindPlayer();
            if (healthBar != null)
            {
                healthBar.Initialize(enemyName, isBoss);
                healthBar.UpdateHealth(_currentHealth, maxHealth, false);
            }
        }

        private void CacheOriginalColors()
        {
            if (bodyRenderers == null) return;
            _originalColors = new Color[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] != null && bodyRenderers[i].material != null)
                {
                    _originalColors[i] = bodyRenderers[i].material.color;
                }
            }
        }

        protected void FindPlayer()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) _playerTransform = playerObj.transform;
        }

        protected virtual void Update()
        {
            if (_playerTransform == null) FindPlayer();

            if (auraRingVisual != null && IsAlive)
            {
                auraRingVisual.Rotate(Vector3.up, 45f * Time.deltaTime);
            }

            UpdateHitFlash();

            if (_state == EnemyAIState.Dead)
            {
                UpdateDeathAnimation();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Playing)
            {
                ResetLimbPoses();
                return;
            }

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }

            if (_state == EnemyAIState.Confused)
            {
                UpdateConfusedState();
                return;
            }

            if (_playerTransform == null) return;

            float distToPlayer = FlatDistance(transform.position, _playerTransform.position);

            switch (_state)
            {
                case EnemyAIState.Idle:
                    ResetLimbPoses();
                    if (distToPlayer <= detectionRange)
                    {
                        OnPlayerDetected();
                        _state = EnemyAIState.Chase;
                    }
                    break;

                case EnemyAIState.Chase:
                    if (distToPlayer > detectionRange * 1.45f)
                    {
                        _state = EnemyAIState.Idle;
                        break;
                    }
                    UpdateChase(distToPlayer);
                    AnimateWalk();
                    break;

                case EnemyAIState.Windup:
                    UpdateWindup();
                    break;

                case EnemyAIState.Attack:
                    UpdateAttack();
                    break;

                case EnemyAIState.Recover:
                    ResetLimbPoses();
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f)
                    {
                        _state = EnemyAIState.Chase;
                    }
                    break;
            }
        }

        protected virtual void OnPlayerDetected() { }

        protected virtual void UpdateChase(float distToPlayer)
        {
            MoveToward(_playerTransform.position, moveSpeed);
            FaceTarget(_playerTransform.position);

            if (distToPlayer <= attackRange && _cooldownTimer <= 0f)
            {
                BeginWindup();
            }
        }

        protected virtual void AnimateWalk()
        {
            _walkCycle += Time.deltaTime * (moveSpeed * 2.1f);
            float swing = Mathf.Sin(_walkCycle) * 32f;

            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 0f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(swing * 0.7f, 0f, 0f);

            if (visualModel != null)
            {
                visualModel.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_walkCycle)) * 0.08f, 0f);
            }
        }

        protected void ResetLimbPoses()
        {
            float t = Time.deltaTime * 10f;
            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.identity, t);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.identity, t);
            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.identity, t);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.identity, t);
            if (weaponPivot != null) weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, Quaternion.identity, t);
            if (visualModel != null) visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, Vector3.zero, t);
        }

        protected virtual void BeginWindup()
        {
            _state = EnemyAIState.Windup;
            _stateTimer = windupDuration;
            // Telegraph: flash bright warning red + raise weapon arm high
            SetTint(new Color(1f, 0.22f, 0.12f));
            Vector3 glintPos = weaponPivot != null ? weaponPivot.position : (transform.position + Vector3.up * 1.8f);
            VfxFactory.SpawnBurst(glintPos, new Color(1f, 0.25f, 0.15f), 6, 3.2f, 0.16f, 0.22f);
        }

        protected virtual void UpdateWindup()
        {
            if (_playerTransform != null) FaceTarget(_playerTransform.position);

            // Raise weapon arm high to telegraph incoming strike
            float t = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.05f, windupDuration));
            if (rightArmPivot != null)
            {
                rightArmPivot.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -115f, t), 0f, -15f);
            }
            if (leftArmPivot != null)
            {
                leftArmPivot.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -60f, t), 0f, 15f);
            }

            // Pulse red warning flash
            float pulse = Mathf.PingPong(Time.time * 22f, 1f);
            SetTint(Color.Lerp(new Color(1f, 0.20f, 0.12f), new Color(1f, 0.72f, 0.22f), pulse));

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                RestoreColors();
                _state = EnemyAIState.Attack;
                ExecuteAttack();
            }
        }

        protected abstract void ExecuteAttack();

        protected virtual void UpdateAttack()
        {
            if (rightArmPivot != null)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(75f, 0f, 0f), Time.deltaTime * 28f);
            }
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _cooldownTimer = attackCooldown;
                _state = EnemyAIState.Recover;
                _stateTimer = 0.14f;
            }
        }

        protected virtual void UpdateConfusedState()
        {
            _confusionTimer -= Time.deltaTime;
            transform.Rotate(Vector3.up, 240f * Time.deltaTime);

            if (confusedVisual != null)
            {
                if (!confusedVisual.activeSelf) confusedVisual.SetActive(true);
                confusedVisual.transform.Rotate(Vector3.up, -320f * Time.deltaTime);
            }

            if (Time.frameCount % 14 == 0)
            {
                VfxFactory.SpawnBurst(transform.position + Vector3.up * 2.2f, new Color(0.85f, 0.85f, 0.3f), 3, 1.8f, 0.16f, 0.35f);
            }

            if (_confusionTimer <= 0f)
            {
                if (confusedVisual != null) confusedVisual.SetActive(false);
                _state = EnemyAIState.Chase;
                if (healthBar != null) healthBar.UpdateHealth(_currentHealth, maxHealth, false);
            }
        }

        public void ApplySmokeConfusion(float duration)
        {
            if (!IsAlive) return;
            _state = EnemyAIState.Confused;
            _confusionTimer = Mathf.Max(_confusionTimer, duration);
            RestoreColors();
            if (confusedVisual != null) confusedVisual.SetActive(true);
            if (healthBar != null) healthBar.UpdateHealth(_currentHealth, maxHealth, true);
        }

        public virtual void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - info.amount);
            _hitFlashTimer = 0.11f;
            SetTint(Color.white);

            Vector3 hitPos = transform.position + Vector3.up * (isBoss ? 1.8f : 1.15f);
            Color sparkColor = info.weaponType == WeaponType.Whip ? new Color(1f, 0.82f, 0.28f) : new Color(1f, 0.55f, 0.22f);
            VfxFactory.SpawnCombatSparks(hitPos, transform.position - info.sourcePosition, sparkColor, isBoss ? 22 : 15);

            FloatingDamageNumber.Spawn(
                transform.position + Vector3.up * (isBoss ? 3.4f : 2.3f),
                "-" + Mathf.RoundToInt(info.amount),
                info.amount >= 36f ? new Color(1f, 0.78f, 0.18f) : Color.white,
                isBoss ? 1.15f : 1.0f
            );

            Vector3 push = transform.position - info.sourcePosition;
            push.y = 0f;
            if (push.sqrMagnitude > 0.001f && info.knockbackForce > 0f)
            {
                float resistance = isBoss ? 0.22f : 0.68f;
                transform.position += push.normalized * (info.knockbackForce * 0.12f * resistance);
            }

            if (_state == EnemyAIState.Idle)
            {
                OnPlayerDetected();
                _state = EnemyAIState.Chase;
            }

            if (healthBar != null)
            {
                healthBar.UpdateHealth(_currentHealth, maxHealth, _state == EnemyAIState.Confused);
            }

            if (_currentHealth <= 0f)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            _state = EnemyAIState.Dead;
            _deathTimer = 0.82f;
            RestoreColors();
            if (confusedVisual != null) confusedVisual.SetActive(false);

            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null) _colliders[i].enabled = false;
                }
            }

            if (healthBar != null)
            {
                healthBar.gameObject.SetActive(false);
            }

            VfxFactory.SpawnBurst(
                transform.position + Vector3.up * 1.2f,
                isBoss ? new Color(1f, 0.35f, 0.85f) : new Color(0.95f, 0.35f, 0.18f),
                isBoss ? 48 : 22,
                isBoss ? 8f : 6f,
                0.32f,
                0.75f
            );

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterEnemyKill();
            }
        }

        protected virtual void UpdateDeathAnimation()
        {
            _deathTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_deathTimer / 0.82f);

            // Dramatic backward collapse + shrink into particles
            transform.Rotate(Vector3.right, -125f * Time.deltaTime);
            transform.localScale = Vector3.Lerp(Vector3.one * 0.15f, _initialScale, t);

            if (_deathTimer <= 0f)
            {
                gameObject.SetActive(false);
            }
        }

        public virtual void ResetEnemy()
        {
            transform.position = _spawnPosition;
            transform.rotation = _spawnRotation;
            transform.localScale = _initialScale;
            _currentHealth = maxHealth;
            _state = EnemyAIState.Idle;
            _cooldownTimer = 0f;
            _confusionTimer = 0f;
            _hitFlashTimer = 0f;
            RestoreColors();
            ResetLimbPoses();
            if (confusedVisual != null) confusedVisual.SetActive(false);

            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null) _colliders[i].enabled = true;
                }
            }

            if (healthBar != null)
            {
                healthBar.gameObject.SetActive(true);
                healthBar.UpdateHealth(_currentHealth, maxHealth, false);
            }

            gameObject.SetActive(true);
        }

        protected void MoveToward(Vector3 targetPos, float speed)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.04f)
            {
                transform.position += dir.normalized * (speed * Time.deltaTime);
            }
        }

        protected void FaceTarget(Vector3 targetPos)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 12f);
            }
        }

        protected float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        protected void TryDealMeleeDamageToPlayer(float range, float damage, float knockback)
        {
            if (_playerTransform == null) return;
            float dist = FlatDistance(transform.position, _playerTransform.position);
            float heightDiff = Mathf.Abs(_playerTransform.position.y - transform.position.y);
            if (dist <= range && heightDiff < 2.4f)
            {
                IDamageable dmgTarget = _playerTransform.GetComponentInParent<IDamageable>();
                if (dmgTarget != null && dmgTarget.IsAlive)
                {
                    dmgTarget.TakeDamage(new DamageInfo(damage, transform.position, knockback, WeaponType.EnemyMelee, gameObject));
                }
            }
        }

        private void UpdateHitFlash()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f && _state != EnemyAIState.Windup)
                {
                    RestoreColors();
                }
            }
        }

        protected void SetTint(Color tint)
        {
            if (bodyRenderers == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] != null && bodyRenderers[i].material != null)
                {
                    bodyRenderers[i].material.color = tint;
                }
            }
        }

        protected void RestoreColors()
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
    }
}
