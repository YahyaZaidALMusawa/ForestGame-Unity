using UnityEngine;
using UnityEngine.UI;

namespace ForestGame.Combat
{
    /// <summary>
    /// World-space floating damage/heal number that pops upward and fades out cleanly.
    /// Uses standard UnityEngine.UI Text (no TextMeshPro).
    /// </summary>
    public class FloatingDamageNumber : MonoBehaviour
    {
        private Text _text;
        private Vector3 _velocity;
        private float _lifetime = 0.85f;
        private float _elapsed;
        private Color _baseColor;
        private Camera _cam;

        public static void Spawn(Vector3 worldPos, string label, Color color, float scaleMultiplier = 1f)
        {
            GameObject go = new GameObject("FloatingDamageNum");
            go.transform.position = worldPos + new Vector3(Random.Range(-0.45f, 0.45f), 0.25f, Random.Range(-0.35f, 0.35f));
            go.transform.localScale = Vector3.one * (0.018f * scaleMultiplier);

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 25;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200f, 70f);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(go.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.font = VfxFactory.GetDefaultFont();
            txt.text = label;
            txt.fontSize = 36;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalOverflow.Overflow;

            Outline outline = txtObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            FloatingDamageNumber fdn = go.AddComponent<FloatingDamageNumber>();
            fdn._text = txt;
            fdn._baseColor = color;
            fdn._velocity = new Vector3(Random.Range(-0.6f, 0.6f), 2.4f, 0f);
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _lifetime);

            transform.position += _velocity * Time.unscaledDeltaTime;
            _velocity.y = Mathf.Lerp(2.6f, 0.3f, t);

            // Pop scale punch at start
            float pop = t < 0.18f ? Mathf.Lerp(0.6f, 1.25f, t / 0.18f) : Mathf.Lerp(1.25f, 0.92f, (t - 0.18f) / 0.82f);
            transform.localScale = Vector3.one * (0.018f * pop);

            if (_text != null)
            {
                Color c = _baseColor;
                c.a = t < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
                _text.color = c;
            }

            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                transform.rotation = _cam.transform.rotation;
            }

            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
