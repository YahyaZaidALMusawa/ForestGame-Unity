using ForestGame.Managers;
using UnityEngine;

namespace ForestGame.Player
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        public static ThirdPersonCamera Instance { get; private set; }

        public Transform target;
        public Vector3 baseOffset = new Vector3(0f, 6.6f, -9.8f);
        public float followSmooth = 8.5f;
        public float lookHeightOffset = 1.6f;
        public float orbitSpeed = 140f;

        private float _yawAngle = 0f;
        private float _shakeTimer;
        private float _shakeIntensity;

        private void Awake()
        {
            Instance = this;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.MainMenu)
            {
                _yawAngle += 14f * Time.deltaTime;
                Quaternion menuRot = Quaternion.Euler(0f, _yawAngle, 0f);
                Vector3 menuPos = target.position + menuRot * new Vector3(0f, 4.2f, -7.5f);
                transform.position = Vector3.Lerp(transform.position, menuPos, Time.deltaTime * 5f);
                transform.LookAt(target.position + Vector3.up * 1.4f);
                return;
            }

            if (Input.GetMouseButton(2))
            {
                _yawAngle += Input.GetAxis("Mouse X") * orbitSpeed * Time.deltaTime * 2f;
            }
            if (Input.GetKey(KeyCode.Z))
            {
                _yawAngle -= orbitSpeed * Time.deltaTime;
            }
            if (Input.GetKey(KeyCode.C))
            {
                _yawAngle += orbitSpeed * Time.deltaTime;
            }

            Quaternion rot = Quaternion.Euler(0f, _yawAngle, 0f);
            Vector3 desiredPos = target.position + rot * baseOffset;

            if (desiredPos.y < 1.5f) desiredPos.y = 1.5f;

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * followSmooth);

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                transform.position += Random.insideUnitSphere * _shakeIntensity;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            Vector3 lookTarget = target.position + Vector3.up * lookHeightOffset;
            transform.LookAt(lookTarget);
        }

        public void Shake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public Vector3 GetCameraFlatForward()
        {
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            return fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
        }

        public Vector3 GetCameraFlatRight()
        {
            Vector3 right = transform.right;
            right.y = 0f;
            return right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
        }

        public void ResetYaw()
        {
            _yawAngle = 0f;
        }
    }
}
