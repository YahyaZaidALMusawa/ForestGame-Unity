using ForestGame.Combat;
using UnityEngine;

namespace ForestGame.Managers
{
    /// <summary>
    /// Spawns and updates atmospheric forest particles around the player:
    /// Stages 1-2: Falling leaves & warm glowing fireflies.
    /// Stages 3-4: Rising ash & glowing twilight/crimson embers.
    /// </summary>
    public class AmbientForestVfx : MonoBehaviour
    {
        public Transform followTarget;

        private ParticleSystem _leavesOrAshPs;
        private ParticleSystem _firefliesOrEmbersPs;
        private int _currentStage = -1;

        private void Awake()
        {
            CreateSystems();
        }

        private void CreateSystems()
        {
            Material mat = VfxFactory.GetParticleMaterial();

            // 1. Falling leaves (S1-S2) / Drifting ash (S3-S4)
            GameObject leavesObj = new GameObject("Ambient_LeavesOrAsh");
            leavesObj.transform.SetParent(transform, false);
            leavesObj.transform.localPosition = new Vector3(0f, 10f, 4f);
            _leavesOrAshPs = leavesObj.AddComponent<ParticleSystem>();
            leavesObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

            var main1 = _leavesOrAshPs.main;
            main1.loop = true;
            main1.startLifetime = 4.5f;
            main1.startSpeed = 1.2f;
            main1.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main1.maxParticles = 120;

            var em1 = _leavesOrAshPs.emission;
            em1.rateOverTime = 22f;

            var shape1 = _leavesOrAshPs.shape;
            shape1.shapeType = ParticleSystemShapeType.Box;
            shape1.scale = new Vector3(28f, 3f, 28f);

            // 2. Fireflies (S1-S2) / Glowing Embers (S3-S4)
            GameObject glowObj = new GameObject("Ambient_FirefliesOrEmbers");
            glowObj.transform.SetParent(transform, false);
            glowObj.transform.localPosition = new Vector3(0f, 2.5f, 4f);
            _firefliesOrEmbersPs = glowObj.AddComponent<ParticleSystem>();
            glowObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

            var main2 = _firefliesOrEmbersPs.main;
            main2.loop = true;
            main2.startLifetime = 3.2f;
            main2.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main2.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.20f);
            main2.maxParticles = 90;

            var em2 = _firefliesOrEmbersPs.emission;
            em2.rateOverTime = 18f;

            var shape2 = _firefliesOrEmbersPs.shape;
            shape2.shapeType = ParticleSystemShapeType.Box;
            shape2.scale = new Vector3(24f, 4.5f, 24f);
        }

        public void SetStage(int stageNumber)
        {
            if (_currentStage == stageNumber) return;
            _currentStage = stageNumber;

            if (_leavesOrAshPs == null || _firefliesOrEmbersPs == null) return;

            var m1 = _leavesOrAshPs.main;
            var m2 = _firefliesOrEmbersPs.main;

            if (stageNumber == 1)
            {
                m1.gravityModifier = 0.08f;
                m1.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.85f, 0.25f, 0.85f), new Color(0.85f, 0.78f, 0.25f, 0.85f));
                m2.gravityModifier = -0.02f;
                m2.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 1f, 0.35f, 0.9f), new Color(0.4f, 1f, 0.55f, 0.9f));
            }
            else if (stageNumber == 2)
            {
                m1.gravityModifier = 0.09f;
                m1.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.58f, 0.18f, 0.85f), new Color(0.75f, 0.35f, 0.15f, 0.85f));
                m2.gravityModifier = -0.03f;
                m2.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.28f, 0.9f), new Color(1f, 0.55f, 0.20f, 0.9f));
            }
            else if (stageNumber == 3)
            {
                m1.gravityModifier = -0.05f;
                m1.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.42f, 0.65f, 0.65f), new Color(0.28f, 0.25f, 0.42f, 0.65f));
                m2.gravityModifier = -0.08f;
                m2.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.40f, 1f, 0.9f), new Color(0.35f, 0.75f, 1f, 0.9f));
            }
            else
            {
                m1.gravityModifier = -0.08f;
                m1.startColor = new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.16f, 0.20f, 0.75f), new Color(0.45f, 0.10f, 0.15f, 0.75f));
                m2.gravityModifier = -0.14f;
                m2.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.22f, 0.18f, 0.95f), new Color(1f, 0.55f, 0.12f, 0.95f));
            }
        }

        private void LateUpdate()
        {
            if (followTarget != null)
            {
                transform.position = new Vector3(followTarget.position.x, 0f, followTarget.position.z);
            }
        }
    }
}
