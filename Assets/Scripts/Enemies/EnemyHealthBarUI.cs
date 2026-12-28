using UnityEngine;
using UnityEngine.UI;

namespace ForestGame.Enemies
{
    /// <summary>
    /// World-space floating health bar above every enemy and boss.
    /// Billboards toward the active camera with smooth trailing damage fill.
    /// </summary>
    public class EnemyHealthBarUI : MonoBehaviour
    {
        public RectTransform fillRect;
        public RectTransform trailFillRect;
        public Image fillImage;
        public Text labelText;
        public Color normalColor = new Color(0.92f, 0.20f, 0.22f);
        public Color bossColor = new Color(0.78f, 0.16f, 0.88f);
        public Color confusedColor = new Color(0.65f, 0.65f, 0.68f);

        private string _baseLabel = "Enemy";
        private bool _isBoss;
        private Camera _cam;
        private float _targetRatio = 1f;
        private float _trailRatio = 1f;

        public void Initialize(string displayName, bool isBoss)
        {
            _baseLabel = displayName;
            _isBoss = isBoss;

            if (labelText != null)
            {
                labelText.text = displayName;
            }

            if (fillImage != null)
            {
                fillImage.color = isBoss ? bossColor : normalColor;
            }
        }

        public void UpdateHealth(float current, float max, bool isConfused)
        {
            _targetRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (fillRect != null)
            {
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = new Vector2(_targetRatio, 1f);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
            }

            if (_trailRatio < _targetRatio) _trailRatio = _targetRatio;

            if (fillImage != null)
            {
                fillImage.color = isConfused ? confusedColor : (_isBoss ? bossColor : normalColor);
            }

            if (labelText != null)
            {
                labelText.text = isConfused ? (_baseLabel + " [? CONFUSED ?]") : _baseLabel;
            }
        }

        private void LateUpdate()
        {
            if (trailFillRect != null && Mathf.Abs(_trailRatio - _targetRatio) > 0.002f)
            {
                _trailRatio = Mathf.Lerp(_trailRatio, _targetRatio, Time.deltaTime * 4.5f);
                trailFillRect.anchorMin = Vector2.zero;
                trailFillRect.anchorMax = new Vector2(_trailRatio, 1f);
                trailFillRect.offsetMin = Vector2.zero;
                trailFillRect.offsetMax = Vector2.zero;
            }

            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                transform.rotation = _cam.transform.rotation;
            }
        }
    }
}
