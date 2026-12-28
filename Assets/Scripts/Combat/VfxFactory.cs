using UnityEngine;

namespace ForestGame.Combat
{
    /// <summary>
    /// Creates procedural VFX using Unity primitives, ParticleSystems, and LineRenderers
    /// with valid Built-in Render Pipeline materials so zero external assets are needed.
    /// </summary>
    public static class VfxFactory
    {
        private static Material _cachedParticleMat;
        private static Material _cachedWhipMat;
        private static Font _cachedFont;

        public static Font GetDefaultFont()
        {
            if (_cachedFont != null) return _cachedFont;
            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null) _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (_cachedFont == null) _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return _cachedFont;
        }

        public static Material GetParticleMaterial()
        {
            if (_cachedParticleMat != null) return _cachedParticleMat;

            Shader shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Standard");

            _cachedParticleMat = new Material(shader);
            _cachedParticleMat.color = Color.white;
            return _cachedParticleMat;
        }

        private static Material GetWhipMaterial()
        {
            if (_cachedWhipMat != null) return _cachedWhipMat;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Standard");
            _cachedWhipMat = new Material(shader);
            _cachedWhipMat.color = Color.white;
            return _cachedWhipMat;
        }

        private static Material CreateColoredMaterial(Color color, bool emissive = true)
        {
            Shader shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = color;
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.5f);
            }
            return mat;
        }

        public static void SpawnBurst(Vector3 position, Color color, int count = 14, float speed = 5f, float size = 0.25f, float lifetime = 0.55f)
        {
            GameObject go = new GameObject("VFX_Burst");
            go.transform.position = position;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = GetParticleMaterial();

            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = 0.65f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;

            ps.Play();
            Object.Destroy(go, lifetime + 0.5f);
        }

        public static void SpawnCombatSparks(Vector3 position, Vector3 hitDirection, Color color, int count = 18)
        {
            GameObject go = new GameObject("VFX_CombatSparks");
            go.transform.position = position;
            if (hitDirection.sqrMagnitude > 0.001f)
            {
                go.transform.rotation = Quaternion.LookRotation(hitDirection.normalized);
            }

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = GetParticleMaterial();

            var main = ps.main;
            main.duration = 0.15f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            main.gravityModifier = 0.9f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.18f;

            ps.Play();
            Object.Destroy(go, 0.9f);
        }

        public static void SpawnDodgeGhost(Vector3 position, Vector3 moveDir, Color color)
        {
            GameObject go = new GameObject("VFX_DodgeTrail");
            go.transform.position = position + Vector3.up * 0.9f;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = GetParticleMaterial();

            var main = ps.main;
            main.duration = 0.22f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 2.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.48f);
            main.startColor = color;
            main.gravityModifier = -0.1f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 14) });
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.7f, 1.3f, 0.7f);

            ps.Play();
            Object.Destroy(go, 0.8f);
        }

        public static void SpawnSmokeCloud(Vector3 position, float radius = 6f, float duration = 5f)
        {
            GameObject go = new GameObject("VFX_SmokeBomb");
            go.transform.position = position + Vector3.up * 0.6f;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = GetParticleMaterial();

            var main = ps.main;
            main.duration = duration;
            main.loop = false;
            main.startLifetime = 1.9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startColor = new Color(0.52f, 0.55f, 0.62f, 0.78f);
            main.gravityModifier = -0.06f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 45) });
            emission.rateOverTime = 18f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius * 0.48f;

            ps.Play();
            Object.Destroy(go, duration + 2.2f);
        }

        public static void SpawnExpandingRing(Vector3 position, Color color, float maxScale = 7f, float duration = 0.45f)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "VFX_ShockwaveRing";
            Object.Destroy(ring.GetComponent<Collider>());
            ring.transform.position = position + Vector3.up * 0.14f;
            ring.transform.localScale = new Vector3(0.6f, 0.05f, 0.6f);

            Renderer rend = ring.GetComponent<Renderer>();
            rend.sharedMaterial = CreateColoredMaterial(color, true);

            RingAnimator anim = ring.AddComponent<RingAnimator>();
            anim.Initialize(maxScale, duration);
        }

        public static void SpawnSlashArc(Vector3 position, Quaternion rotation, Color color, float scale = 2.4f, float duration = 0.18f)
        {
            GameObject slash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slash.name = "VFX_Slash";
            Object.Destroy(slash.GetComponent<Collider>());
            slash.transform.position = position;
            slash.transform.rotation = rotation;
            slash.transform.localScale = new Vector3(scale, 0.07f, 0.62f);

            Renderer rend = slash.GetComponent<Renderer>();
            rend.sharedMaterial = CreateColoredMaterial(color, true);

            Object.Destroy(slash, duration);
        }

        public static void SpawnWhipLine(Vector3 start, Vector3 end, Color color, float duration = 0.22f)
        {
            GameObject lineObj = new GameObject("VFX_Whip");
            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.sharedMaterial = GetWhipMaterial();
            lr.positionCount = 10;
            lr.startWidth = 0.18f;
            lr.endWidth = 0.04f;
            lr.startColor = color;
            lr.endColor = new Color(1f, 0.96f, 0.6f);

            WhipAnimator anim = lineObj.AddComponent<WhipAnimator>();
            anim.Initialize(lr, start, end, duration);
        }

        private class WhipAnimator : MonoBehaviour
        {
            private LineRenderer _lr;
            private Vector3 _start;
            private Vector3 _end;
            private float _duration;
            private float _elapsed;

            public void Initialize(LineRenderer lr, Vector3 start, Vector3 end, float duration)
            {
                _lr = lr;
                _start = start;
                _end = end;
                _duration = Mathf.Max(0.05f, duration);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float reach = Mathf.Sin(t * Mathf.PI);

                Vector3 currentEnd = Vector3.Lerp(_start, _end, Mathf.Clamp01(t * 2.1f));
                Vector3 dir = (currentEnd - _start);
                Vector3 right = dir.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, dir.normalized) : Vector3.right;

                int count = _lr.positionCount;
                for (int i = 0; i < count; i++)
                {
                    float seg = i / (float)(count - 1);
                    Vector3 pt = Vector3.Lerp(_start, currentEnd, seg);
                    float wave = Mathf.Sin(seg * Mathf.PI * 2.5f - t * 14f) * 0.36f * (1f - seg) * reach;
                    pt += right * wave + Vector3.up * (Mathf.Sin(seg * Mathf.PI) * 0.25f);
                    _lr.SetPosition(i, pt);
                }

                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }
        }

        private class RingAnimator : MonoBehaviour
        {
            private float _maxScale;
            private float _duration;
            private float _elapsed;

            public void Initialize(float maxScale, float duration)
            {
                _maxScale = maxScale;
                _duration = Mathf.Max(0.05f, duration);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float s = Mathf.Lerp(0.6f, _maxScale, t);
                transform.localScale = new Vector3(s, 0.06f * (1f - t * 0.8f), s);

                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
