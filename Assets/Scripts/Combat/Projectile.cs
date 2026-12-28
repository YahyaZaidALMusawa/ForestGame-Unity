using ForestGame.Managers;
using UnityEngine;

namespace ForestGame.Combat
{
    public class Projectile : MonoBehaviour
    {
        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _lifetime;
        private GameObject _owner;

        public void Initialize(Vector3 direction, float speed, float damage, float lifetime, GameObject owner)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _lifetime = lifetime;
            _owner = owner;
        }

        private void Update()
        {
            transform.position += _direction * (_speed * Time.deltaTime);
            _lifetime -= Time.deltaTime;
            if (_lifetime <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_owner != null && (other.gameObject == _owner || other.transform.IsChildOf(_owner.transform)))
            {
                return;
            }

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable != null && other.CompareTag("Player"))
            {
                DamageInfo info = new DamageInfo(
                    _damage,
                    transform.position,
                    5f,
                    WeaponType.EnemyProjectile,
                    _owner
                );
                damageable.TakeDamage(info);
                VfxFactory.SpawnBurst(transform.position, new Color(0.8f, 0.2f, 1f), 10, 4f, 0.22f, 0.35f);
                Destroy(gameObject);
                return;
            }

            if (!other.isTrigger && other.GetComponentInParent<ForestGame.Enemies.EnemyBase>() == null)
            {
                VfxFactory.SpawnBurst(transform.position, new Color(0.6f, 0.2f, 0.8f), 6, 3f, 0.18f, 0.25f);
                Destroy(gameObject);
            }
        }
    }
}
