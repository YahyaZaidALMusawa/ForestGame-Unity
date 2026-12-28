using ForestGame.Combat;
using UnityEngine;

namespace ForestGame.Enemies
{
    public class MinionEnemy : EnemyBase
    {
        [Header("Minion Attack Style")]
        public float lungeSpeed = 14f;
        public float lungeDuration = 0.22f;
        public bool canStrafe = false;

        private Vector3 _lungeDir;
        private bool _hasDealtDamageThisSwing;
        private float _strafeSign = 1f;

        protected override void Awake()
        {
            base.Awake();
            isBoss = false;
            _strafeSign = Random.value > 0.5f ? 1f : -1f;
        }

        protected override void UpdateChase(float distToPlayer)
        {
            FaceTarget(_playerTransform.position);

            if (canStrafe && distToPlayer < attackRange * 1.9f && distToPlayer > attackRange * 0.8f)
            {
                Vector3 toPlayer = (_playerTransform.position - transform.position);
                toPlayer.y = 0f;
                Vector3 strafe = Vector3.Cross(Vector3.up, toPlayer.normalized) * _strafeSign;
                Vector3 move = (toPlayer.normalized * 0.7f + strafe * 0.65f).normalized;
                transform.position += move * (moveSpeed * Time.deltaTime);
            }
            else
            {
                MoveToward(_playerTransform.position, moveSpeed);
            }

            if (distToPlayer <= attackRange && _cooldownTimer <= 0f)
            {
                BeginWindup();
            }
        }

        protected override void ExecuteAttack()
        {
            _stateTimer = lungeDuration;
            _hasDealtDamageThisSwing = false;

            if (_playerTransform != null)
            {
                Vector3 dir = _playerTransform.position - transform.position;
                dir.y = 0f;
                _lungeDir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            }
            else
            {
                _lungeDir = transform.forward;
            }

            VfxFactory.SpawnSlashArc(
                transform.position + Vector3.up * 1f + _lungeDir * 1.1f,
                Quaternion.LookRotation(_lungeDir),
                new Color(1f, 0.45f, 0.2f),
                1.9f,
                0.16f
            );
        }

        protected override void UpdateAttack()
        {
            transform.position += _lungeDir * (lungeSpeed * Time.deltaTime);

            if (!_hasDealtDamageThisSwing)
            {
                if (_playerTransform != null && FlatDistance(transform.position, _playerTransform.position) <= attackRange + 0.6f)
                {
                    _hasDealtDamageThisSwing = true;
                    TryDealMeleeDamageToPlayer(attackRange + 0.8f, attackDamage, knockbackForce);
                }
            }

            base.UpdateAttack();
        }
    }
}
