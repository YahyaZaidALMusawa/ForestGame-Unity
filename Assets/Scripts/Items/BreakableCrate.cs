using ForestGame.Combat;
using UnityEngine;

namespace ForestGame.Items
{
    public class BreakableCrate : MonoBehaviour, IDamageable
    {
        public float maxHealth = 20f;
        public PickupItem hiddenItem;

        private float _currentHealth;
        private bool _broken;
        private Collider _collider;
        private Renderer[] _renderers;

        public bool IsAlive { get { return !_broken; } }

        private void Awake()
        {
            _currentHealth = maxHealth;
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_broken) return;

            // Only player attacks break crates
            if (info.attacker != null && !info.attacker.CompareTag("Player")) return;

            _currentHealth -= info.amount;
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.5f, new Color(0.65f, 0.42f, 0.20f), 8, 4f, 0.2f, 0.35f);

            if (_currentHealth <= 0f)
            {
                Break();
            }
        }

        private void Break()
        {
            _broken = true;
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(0.55f, 0.35f, 0.16f), 18, 6f, 0.28f, 0.55f);

            if (_collider != null) _collider.enabled = false;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null) _renderers[i].enabled = false;
                }
            }

            if (hiddenItem != null)
            {
                hiddenItem.RevealFromCrate();
            }
        }

        public void ResetCrate()
        {
            _broken = false;
            _currentHealth = maxHealth;
            if (_collider != null) _collider.enabled = true;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null) _renderers[i].enabled = true;
                }
            }
        }
    }
}
