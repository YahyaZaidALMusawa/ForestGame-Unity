using UnityEngine;

namespace ForestGame.Managers
{
    /// <summary>
    /// Smoothly transitions fog, ambient lighting, directional light, and sky tint
    /// across the 4 connected forest stages so deeper stages feel darker and more dangerous.
    /// </summary>
    public class ForestAtmosphereController : MonoBehaviour
    {
        public Light directionalLight;
        public Camera targetCamera;
        public float transitionSpeed = 2.2f;

        private StageData _targetStage;
        private bool _hasTarget;

        private void Awake()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        public void ApplyStageAtmosphere(StageData stage, bool immediate = false)
        {
            if (stage == null) return;
            _targetStage = stage;
            _hasTarget = true;

            if (immediate)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = stage.fogColor;
                RenderSettings.fogDensity = stage.fogDensity;
                RenderSettings.ambientLight = stage.ambientLight;

                if (directionalLight != null)
                {
                    directionalLight.color = stage.directionalLightColor;
                    directionalLight.intensity = stage.directionalLightIntensity;
                }

                if (targetCamera != null)
                {
                    targetCamera.backgroundColor = stage.skyBackgroundColor;
                }
            }
        }

        private void Update()
        {
            if (!_hasTarget || _targetStage == null) return;

            float t = Time.deltaTime * transitionSpeed;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, _targetStage.fogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, _targetStage.fogDensity, t);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, _targetStage.ambientLight, t);

            if (directionalLight != null)
            {
                directionalLight.color = Color.Lerp(directionalLight.color, _targetStage.directionalLightColor, t);
                directionalLight.intensity = Mathf.Lerp(directionalLight.intensity, _targetStage.directionalLightIntensity, t);
            }

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = Color.Lerp(targetCamera.backgroundColor, _targetStage.skyBackgroundColor, t);
            }
        }
    }
}
