using ForestGame.Managers;
using UnityEngine;

namespace ForestGame.Combat
{
    public struct DamageInfo
    {
        public float amount;
        public Vector3 sourcePosition;
        public float knockbackForce;
        public WeaponType weaponType;
        public GameObject attacker;

        public DamageInfo(float amount, Vector3 sourcePosition, float knockbackForce, WeaponType weaponType, GameObject attacker = null)
        {
            this.amount = amount;
            this.sourcePosition = sourcePosition;
            this.knockbackForce = knockbackForce;
            this.weaponType = weaponType;
            this.attacker = attacker;
        }
    }
}
