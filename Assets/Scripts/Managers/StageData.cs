using System;
using UnityEngine;

namespace ForestGame.Managers
{
    [Serializable]
    public class StageData
    {
        public int stageNumber = 1;
        public string stageTitle = "Stage 1 - Sunlit Outskirts";
        public float startZ = 6f;
        public float endZ = 95f;
        public Vector3 playerSpawnPoint = new Vector3(0f, 1.1f, 6f);
        public Vector3 bossArenaCenter = new Vector3(0f, 0f, 82f);

        [Header("Atmosphere")]
        public Color fogColor = new Color(0.55f, 0.72f, 0.60f);
        public float fogDensity = 0.008f;
        public Color ambientLight = new Color(0.45f, 0.52f, 0.45f);
        public Color directionalLightColor = new Color(1.0f, 0.95f, 0.82f);
        public float directionalLightIntensity = 1.15f;
        public Color skyBackgroundColor = new Color(0.45f, 0.68f, 0.80f);

        [Header("Stage Upgrade Bonuses (Applied on Entry to Next Stage)")]
        public float maxHealthBonus = 30f;
        public float attackDamageBonus = 8f;
        public float defenseReductionBonus = 0.08f;
    }
}
