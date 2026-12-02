using UnityEngine;

namespace ZoneZero
{
    /// <summary>First-person motor for the local player: touch look/strafe,
    /// sprint, crouch, jump, gravity, footsteps. Also accepts mouse/keyboard
    /// in the editor for fast iteration (WASD + mouse, Shift, C, Space).</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public bool IsCrouched { get; private set; }
        public bool IsSprinting => _sprint && _moveInput.y > 0.1f && !IsCrouched && _grounded;
        public float VerticalSpeed => _velY;
        public bool InVehicle { get; set; }

        private CharacterController _cc;
        private float _yaw, _pitch;
        private Vector2 _moveInput;
        private float _velY;
        private bool _grounded;
        private bool _sprint;
        private float _footTimer;
        private float _standHeight = 1.8f, _crouchHeight = 1.1f;
        private float _bobT;
        private Vector3 _camBasePos;

        private const float CamStandY = 1.62f;
        private const float CamCrouchY = 1.02f;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            Cam = GetComponentInChildren<Camera>();
            _camBasePos = Cam.transform.localPosition;
            _yaw = transform.eulerAngles.y;
        }

        private void OnEnable() => Cursor.lockState = CursorLockMode.Locked;

        private void Update()
        {
            if (InVehicle) return;
            ReadInput();
            ApplyLook();
            ApplyMovement();
            Footsteps();
        }

        // ------------------------------------------------------------------ input
        private void ReadInput()
        {
            Vector2 touchMove = TouchControls.Move;
            Vector2 keyMove = Vector2.zero;
            if (Input.GetKey(KeyCode.W)) keyMove.y += 1;
            if (Input.GetKey(KeyCode.S)) keyMove.y -= 1;
            if (Input.GetKey(KeyCode.D)) keyMove.x += 1;
            if (Input.GetKey(KeyCode.A)) keyMove.x -= 1;
            _moveInput = keyMove != Vector2.zero ? keyMove : touchMove;

            bool sprintKey = Input.GetKey(KeyCode.LeftShift);
            _sprint = sprintKey || TouchControls.SprintHeld;

            if (TouchControls.CrouchPressed || Input.GetKeyDown(KeyCode.C)) ToggleCrouch();
            if (TouchControls.JumpPressed || Input.GetKeyDown(KeyCode.Space)) _jumpQueued = true;

            Vector2 look = TouchControls.LookDelta;
            look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 8f;
            _lookDelta = look;
        }

        private Vector2 _lookDelta;
        private bool _jumpQueued;

        private void ApplyLook()
        {
            _yaw += _lookDelta.x * GameConfig.LookSensitivity * 0.1f;
            _pitch = Mathf.Clamp(_pitch - _lookDelta.y * GameConfig.LookSensitivity * 0.1f, -85f, 85f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            Cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void ApplyMovement()
        {
            float speed = IsCrouched ? GameConfig.PlayerCrouchSpeed
                : IsSprinting ? GameConfig.PlayerSprintSpeed
                : GameConfig.PlayerWalkSpeed;

            var fwd = transform.forward * _moveInput.y;
            var right = transform.right * _moveInput.x;
            var planar = (fwd + right).normalized * speed * Mathf.Clamp01(_moveInput.magnitude);

            _grounded = _cc.isGrounded;
            if (_grounded)
            {
                if (_velY < 0f) _velY = -2f;
                if (_jumpQueued && !IsCrouched)
                {
                    _velY = Mathf.Sqrt(GameConfig.PlayerJumpHeight * -2f * GameConfig.PlayerGravity);
                    Sfx.Play("sfx_footstep", transform.position, 0.7f, 1.2f);
                }
            }
            _jumpQueued = false;
            _velY += GameConfig.PlayerGravity * Time.deltaTime;

            var motion = (planar + Vector3.up * _velY) * Time.deltaTime;
            _cc.Move(motion);

            // camera height + subtle head bob
            float targetCamY = IsCrouched ? CamCrouchY : CamStandY;
            _bobT += Time.deltaTime * (IsSprinting ? 11f : 7f) * Mathf.Clamp01(_moveInput.magnitude);
            var bob = new Vector3(Mathf.Cos(_bobT * 0.5f) * 0.012f, Mathf.Sin(_bobT) * 0.02f, 0f);
            _camBasePos = Vector3.Lerp(_camBasePos, new Vector3(0f, targetCamY, 0f), Time.deltaTime * 9f);
            Cam.transform.localPosition = _camBasePos + bob;
        }

        private void ToggleCrouch()
        {
            IsCrouched = !IsCrouched;
            _cc.height = IsCrouched ? _crouchHeight : _standHeight;
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
        }

        private void Footsteps()
        {
            bool moving = _moveInput.magnitude > 0.3f && _grounded;
            _footTimer -= Time.deltaTime;
            if (moving && _footTimer <= 0f)
            {
                Sfx.Play("sfx_footstep", transform.position, IsSprinting ? 0.8f : 0.45f, IsCrouched ? 0.9f : 1f);
                _footTimer = IsSprinting ? 0.32f : IsCrouched ? 0.55f : 0.42f;
            }
        }

        /// <summary>Called by WeaponSystem to inject recoil.</summary>
        public void AddRecoil(float degrees)
        {
            _pitch = Mathf.Clamp(_pitch + degrees, -85f, 85f);
            _yaw += Random.Range(-degrees, degrees) * 0.4f;
        }
    }
}
