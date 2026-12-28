using System;
using ForestGame.Combat;
using ForestGame.Managers;
using UnityEngine;

namespace ForestGame.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 7.2f;
        public float sprintSpeed = 11.5f;
        public float rotationSpeed = 14f;
        public float jumpHeight = 2.0f;
        public float gravity = -24f;

        [Header("Dodge (Q / E or Double Tap A / D)")]
        public float dodgeSpeed = 20.5f;
        public float dodgeDuration = 0.24f;
        public float dodgeCooldown = 0.52f;
        public float doubleTapWindow = 0.28f;

        [Header("Combat Flight Aid (Item 5)")]
        public float combatFlightSpeed = 14.5f;
        public float combatFlightMaxDistance = 26f;
        public float combatFlightMaxDuration = 3.5f;
        public float combatFlightHeight = 3.4f;

        [Header("Articulated Rig References")]
        public Transform visualRoot;
        public Transform leftArmPivot;
        public Transform rightArmPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform capePivot;
        public GameObject wingsVisual;
        public Transform leftWingPivot;
        public Transform rightWingPivot;

        private CharacterController _cc;
        private PlayerStats _stats;
        private PlayerCombat _combat;
        private Vector3 _velocity;
        private Vector3 _externalKnockback;
        private float _walkCycle;

        // Dodge state
        private bool _isDodging;
        private int _dodgeSideSign;
        private float _dodgeTimer;
        private float _dodgeCooldownTimer;
        private Vector3 _dodgeDirection;
        private float _lastATapTime = -10f;
        private float _lastDTapTime = -10f;

        // Combat Flight Tool state
        private bool _isCombatFlying;
        private float _combatFlightTimer;
        private float _combatFlightDistanceMoved;
        private Vector3 _lastFlightPos;

        // Aerial Stage Transition state
        private bool _isAerialTransition;
        private Vector3 _transitionStart;
        private Vector3 _transitionEnd;
        private float _transitionDuration;
        private float _transitionElapsed;
        private Action _onTransitionComplete;

        public bool IsControlLocked
        {
            get
            {
                return _isAerialTransition ||
                       (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Playing);
            }
        }

        public bool IsCombatFlying { get { return _isCombatFlying; } }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _stats = GetComponent<PlayerStats>();
            _combat = GetComponent<PlayerCombat>();
            if (wingsVisual != null) wingsVisual.SetActive(false);
        }

        private void Update()
        {
            if (_isAerialTransition)
            {
                UpdateAerialTransition();
                AnimateWingFlap();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Playing)
            {
                AnimateIdlePose();
                return;
            }

            if (_dodgeCooldownTimer > 0f)
            {
                _dodgeCooldownTimer -= Time.deltaTime;
            }

            UpdateCombatFlight();
            if (_isCombatFlying)
            {
                AnimateWingFlap();
                return;
            }

            UpdateDodgeInput();
            if (_isDodging)
            {
                UpdateDodging();
                return;
            }

            UpdateNormalMovement();
        }

        private void UpdateNormalMovement()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            Vector3 camFwd = ThirdPersonCamera.Instance != null ? ThirdPersonCamera.Instance.GetCameraFlatForward() : Vector3.forward;
            Vector3 camRight = ThirdPersonCamera.Instance != null ? ThirdPersonCamera.Instance.GetCameraFlatRight() : Vector3.right;

            Vector3 moveDir = (camFwd * v + camRight * h);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            bool isMoving = moveDir.sqrMagnitude > 0.01f;
            bool isSprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float speed = isSprinting ? sprintSpeed : walkSpeed;

            if (isMoving)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }

            if (_cc.isGrounded && _velocity.y < 0f)
            {
                _velocity.y = -3f;
            }

            if (_cc.isGrounded && Input.GetKeyDown(KeyCode.Space))
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                VfxFactory.SpawnBurst(transform.position, new Color(0.75f, 0.90f, 0.72f), 7, 2.8f, 0.14f, 0.25f);
            }

            _velocity.y += gravity * Time.deltaTime;

            Vector3 totalMove = moveDir * speed + _externalKnockback;
            totalMove.y = _velocity.y;

            _externalKnockback = Vector3.Lerp(_externalKnockback, Vector3.zero, Time.deltaTime * 10f);
            _cc.Move(totalMove * Time.deltaTime);

            AnimateLocomotion(isMoving, isSprinting);
        }

        private void AnimateLocomotion(bool isMoving, bool isSprinting)
        {
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 14f);
            }

            if (isMoving && _cc.isGrounded)
            {
                float freq = isSprinting ? 14f : 9.5f;
                float swingAmp = isSprinting ? 44f : 30f;
                _walkCycle += Time.deltaTime * freq;
                float swing = Mathf.Sin(_walkCycle) * swingAmp;

                if (visualRoot != null)
                {
                    float bob = Mathf.Abs(Mathf.Sin(_walkCycle)) * (isSprinting ? 0.10f : 0.055f);
                    visualRoot.localPosition = new Vector3(0f, bob, 0f);
                }

                if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
                if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Euler(-swing, 0f, 0f);

                bool swingingSword = _combat != null && _combat.IsSwordSwinging;
                bool swingingWhip = _combat != null && _combat.IsWhipSwinging;

                if (leftArmPivot != null && !swingingWhip)
                {
                    leftArmPivot.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 0f);
                }
                if (rightArmPivot != null && !swingingSword)
                {
                    rightArmPivot.localRotation = Quaternion.Euler(swing * 0.8f, 0f, 0f);
                }

                if (capePivot != null)
                {
                    float capeAngle = (isSprinting ? 34f : 18f) + Mathf.Sin(_walkCycle * 1.4f) * 6f;
                    capePivot.localRotation = Quaternion.Lerp(capePivot.localRotation, Quaternion.Euler(capeAngle, 0f, 0f), Time.deltaTime * 10f);
                }
            }
            else
            {
                AnimateIdlePose();
            }
        }

        private void AnimateIdlePose()
        {
            if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, Vector3.zero, Time.deltaTime * 10f);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 12f);
            }
            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 12f);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 12f);

            bool swingingSword = _combat != null && _combat.IsSwordSwinging;
            bool swingingWhip = _combat != null && _combat.IsWhipSwinging;
            if (leftArmPivot != null && !swingingWhip) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            if (rightArmPivot != null && !swingingSword) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.identity, Time.deltaTime * 10f);

            if (capePivot != null)
            {
                float breath = 8f + Mathf.Sin(Time.time * 2.2f) * 3f;
                capePivot.localRotation = Quaternion.Slerp(capePivot.localRotation, Quaternion.Euler(breath, 0f, 0f), Time.deltaTime * 8f);
            }
        }

        private void AnimateWingFlap()
        {
            float flap = Mathf.Sin(Time.time * 15f) * 28f;
            if (leftWingPivot != null) leftWingPivot.localRotation = Quaternion.Euler(12f, -15f, 18f + flap);
            if (rightWingPivot != null) rightWingPivot.localRotation = Quaternion.Euler(12f, 15f, -18f - flap);
        }

        private void UpdateDodgeInput()
        {
            if (_isDodging || _dodgeCooldownTimer > 0f) return;

            int dodgeSide = 0;

            if (Input.GetKeyDown(KeyCode.Q))
            {
                dodgeSide = -1;
            }
            else if (Input.GetKeyDown(KeyCode.E))
            {
                dodgeSide = 1;
            }
            else if (Input.GetKeyDown(KeyCode.A))
            {
                if (Time.time - _lastATapTime <= doubleTapWindow)
                {
                    dodgeSide = -1;
                    _lastATapTime = -10f;
                }
                else
                {
                    _lastATapTime = Time.time;
                }
            }
            else if (Input.GetKeyDown(KeyCode.D))
            {
                if (Time.time - _lastDTapTime <= doubleTapWindow)
                {
                    dodgeSide = 1;
                    _lastDTapTime = -10f;
                }
                else
                {
                    _lastDTapTime = Time.time;
                }
            }

            if (dodgeSide != 0)
            {
                Vector3 camRight = ThirdPersonCamera.Instance != null ? ThirdPersonCamera.Instance.GetCameraFlatRight() : transform.right;
                StartDodge(camRight * dodgeSide, dodgeSide);
            }
        }

        private void StartDodge(Vector3 dir, int sideSign)
        {
            _isDodging = true;
            _dodgeSideSign = sideSign;
            _dodgeTimer = dodgeDuration;
            _dodgeCooldownTimer = dodgeCooldown;
            _dodgeDirection = dir.normalized;
            _stats.SetDodgeInvulnerable(true);

            VfxFactory.SpawnDodgeGhost(transform.position, _dodgeDirection, new Color(0.42f, 0.92f, 1f, 0.85f));
        }

        private void UpdateDodging()
        {
            _dodgeTimer -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(_dodgeTimer / dodgeDuration);

            if (visualRoot != null)
            {
                float rollAngle = -_dodgeSideSign * Mathf.Lerp(0f, 360f, progress);
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, rollAngle);
            }

            Vector3 move = _dodgeDirection * dodgeSpeed;
            move.y = _cc.isGrounded ? -2f : _velocity.y;
            _cc.Move(move * Time.deltaTime);

            if (Time.frameCount % 3 == 0)
            {
                VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.4f, new Color(0.55f, 0.95f, 1f, 0.65f), 2, 1.5f, 0.16f, 0.22f);
            }

            if (_dodgeTimer <= 0f)
            {
                _isDodging = false;
                if (visualRoot != null) visualRoot.localRotation = Quaternion.identity;
                _stats.SetDodgeInvulnerable(false);
            }
        }

        public bool ActivateCombatFlight()
        {
            if (_isCombatFlying || _isAerialTransition) return false;

            _isCombatFlying = true;
            _combatFlightTimer = combatFlightMaxDuration;
            _combatFlightDistanceMoved = 0f;
            _lastFlightPos = transform.position;
            _velocity.y = 0f;

            _stats.SetFlightInvulnerable(true);
            if (wingsVisual != null) wingsVisual.SetActive(true);
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.9f, 0.35f), 24, 6.5f, 0.25f, 0.55f);
            return true;
        }

        private void UpdateCombatFlight()
        {
            if (!_isCombatFlying) return;

            _combatFlightTimer -= Time.deltaTime;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 camFwd = ThirdPersonCamera.Instance != null ? ThirdPersonCamera.Instance.GetCameraFlatForward() : Vector3.forward;
            Vector3 camRight = ThirdPersonCamera.Instance != null ? ThirdPersonCamera.Instance.GetCameraFlatRight() : Vector3.right;

            Vector3 horizDir = (camFwd * v + camRight * h);
            if (horizDir.sqrMagnitude < 0.05f)
            {
                horizDir = transform.forward;
            }
            horizDir.Normalize();

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(horizDir, Vector3.up), Time.deltaTime * 12f);

            float targetY = combatFlightHeight;
            float verticalVel = (targetY - transform.position.y) * 5f;

            Vector3 flyMove = horizDir * combatFlightSpeed;
            flyMove.y = verticalVel;
            _cc.Move(flyMove * Time.deltaTime);

            Vector3 flatDelta = transform.position - _lastFlightPos;
            flatDelta.y = 0f;
            _combatFlightDistanceMoved += flatDelta.magnitude;
            _lastFlightPos = transform.position;

            if (Time.frameCount % 4 == 0)
            {
                VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.88f, 0.3f), 4, 2.5f, 0.18f, 0.32f);
            }

            if (_combatFlightTimer <= 0f || _combatFlightDistanceMoved >= combatFlightMaxDistance)
            {
                EndCombatFlight();
            }
        }

        private void EndCombatFlight()
        {
            _isCombatFlying = false;
            _stats.SetFlightInvulnerable(false);
            if (wingsVisual != null) wingsVisual.SetActive(false);
        }

        public void StartAerialTransition(Vector3 destination, float duration, Action onComplete)
        {
            EndCombatFlight();
            _isDodging = false;
            if (visualRoot != null) visualRoot.localRotation = Quaternion.identity;
            _stats.SetDodgeInvulnerable(false);
            _stats.SetFlightInvulnerable(true);

            _isAerialTransition = true;
            _transitionStart = transform.position;
            _transitionEnd = destination;
            _transitionDuration = Mathf.Max(1.0f, duration);
            _transitionElapsed = 0f;
            _onTransitionComplete = onComplete;

            if (wingsVisual != null) wingsVisual.SetActive(true);
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 1.2f, new Color(0.5f, 0.95f, 1f), 32, 7.5f, 0.3f, 0.75f);
        }

        private void UpdateAerialTransition()
        {
            _transitionElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_transitionElapsed / _transitionDuration);

            Vector3 pos = Vector3.Lerp(_transitionStart, _transitionEnd, t);
            float arcHeight = Mathf.Sin(t * Mathf.PI) * 12f;
            pos.y += arcHeight;

            _cc.enabled = false;
            transform.position = pos;
            Vector3 lookDir = (_transitionEnd - _transitionStart);
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir.normalized), Time.deltaTime * 8f);
            }
            _cc.enabled = true;

            if (Time.frameCount % 3 == 0)
            {
                VfxFactory.SpawnBurst(transform.position + Vector3.up * 1f, new Color(0.65f, 0.95f, 1f), 5, 3f, 0.22f, 0.4f);
            }

            if (t >= 1f)
            {
                _isAerialTransition = false;
                _stats.SetFlightInvulnerable(false);
                if (wingsVisual != null) wingsVisual.SetActive(false);

                Action cb = _onTransitionComplete;
                _onTransitionComplete = null;
                if (cb != null) cb.Invoke();
            }
        }

        public void TeleportTo(Vector3 position)
        {
            EndCombatFlight();
            _isDodging = false;
            _isAerialTransition = false;
            _velocity = Vector3.zero;
            _externalKnockback = Vector3.zero;
            if (visualRoot != null) visualRoot.localRotation = Quaternion.identity;

            _cc.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.identity;
            _cc.enabled = true;
        }

        public void ApplyExternalKnockback(Vector3 impulse)
        {
            if (_isAerialTransition || _isCombatFlying) return;
            _externalKnockback += impulse;
        }
    }
}
