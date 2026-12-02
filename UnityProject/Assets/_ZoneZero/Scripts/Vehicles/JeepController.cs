using UnityEngine;

namespace ZoneZero
{
    /// <summary>Arcade jeep: raycast suspension feel without WheelCollider tuning
    /// pain - Rigidbody driven, sticks to the ground, tilts with the slope.
    /// The local player enters with the USE button when close, exits the same way.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class JeepController : MonoBehaviour
    {
        public bool Occupied => Driver != null;
        public Transform Driver { get; private set; }
        public Transform SeatPoint;
        public Transform ExitPoint;

        private Rigidbody _rb;
        private PlayerController _playerCtrl;
        private float _steer;
        private const float MaxSpeed = 16f;
        private const float Accel = 14f;
        private const float BrakeDrag = 2.5f;
        private const float TurnRate = 70f;
        private const float GroundRay = 1.2f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 900f;
            _rb.centerOfMass = new Vector3(0f, 0.2f, 0f);
            if (SeatPoint == null) SeatPoint = transform.Find("seat");
            if (ExitPoint == null) ExitPoint = transform.Find("exit");
        }

        private void Update()
        {
            if (!Occupied || _playerCtrl == null) return;

            float throttle = TouchControls.Move.y;
            float steerIn = TouchControls.Move.x;

            // forward/reverse force along the jeep's local forward
            var fwd = transform.forward;
            float speedAlong = Vector3.Dot(_rb.velocity, fwd);
            bool grounded = IsGrounded();
            if (grounded)
            {
                if (Mathf.Abs(throttle) > 0.1f)
                {
                    float target = throttle * MaxSpeed;
                    float accel = speedAlong < target ? Accel : -BrakeDrag;
                    _rb.AddForce(fwd * accel, ForceMode.Acceleration);
                }
                else
                {
                    _rb.velocity = Vector3.Lerp(_rb.velocity, new Vector3(_rb.velocity.x * 0.98f, _rb.velocity.y, _rb.velocity.z * 0.98f), Time.deltaTime * 2f);
                }

                _steer = Mathf.MoveTowards(_steer, steerIn, Time.deltaTime * 3.5f);
                float turn = _steer * TurnRate * Time.deltaTime * Mathf.Clamp01(Mathf.Abs(speedAlong) / 4f) * Mathf.Sign(speedAlong == 0 ? 1 : speedAlong);
                transform.Rotate(0f, turn, 0f, Space.World);
            }

            _rb.velocity = Vector3.ClampMagnitude(_rb.velocity, MaxSpeed * 1.4f);

            // exit
            if (TouchControls.InteractPressed || Input.GetKeyDown(KeyCode.F)) Eject();
        }

        private bool IsGrounded()
        {
            return Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, GroundRay + 0.5f);
        }

        public bool TryEnter(PlayerController player)
        {
            if (Occupied) return false;
            Driver = player.transform;
            _playerCtrl = player;
            player.InVehicle = true;
            player.transform.SetParent(SeatPoint != null ? SeatPoint : transform, false);
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            return true;
        }

        private void Eject()
        {
            if (!Occupied) return;
            var player = _playerCtrl;
            Driver = null;
            _playerCtrl = null;
            player.InVehicle = false;
            player.transform.SetParent(null, true);
            var exitPos = ExitPoint != null ? ExitPoint.position : transform.position + transform.right * -2f;
            player.transform.position = exitPos + Vector3.up * 0.5f;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
        }

        private void OnCollisionEnter(Collision col)
        {
            // ram damage to characters
            if (col.relativeVelocity.magnitude < 6f) return;
            foreach (var contact in col.contacts)
            {
                var vit = contact.otherCollider.GetComponentInParent<CharacterVitals>();
                if (vit != null && Occupied)
                    vit.TakeDamage(col.relativeVelocity.magnitude * 2.5f, contact.point, col.relativeVelocity.normalized, -3, false);
            }
        }
    }

    /// <summary>Small trigger helper: shows the USE prompt and routes the
    /// interact press to the nearest jeep.</summary>
    public class JeepInteractor : MonoBehaviour
    {
        private JeepController _nearest;
        private float _scanT;
        private PlayerController _player;

        private void Update()
        {
            _player = _player != null ? _player : GetComponent<PlayerController>();
            if (_player == null) return;
            _scanT -= Time.deltaTime;
            if (_scanT <= 0f)
            {
                _scanT = 0.25f;
                _nearest = null;
                float best = 3.5f;
                foreach (var jeep in FindObjectsOfType<JeepController>())
                {
                    float d = Vector3.Distance(jeep.transform.position, transform.position);
                    if (d < best) { best = d; _nearest = jeep; }
                }
            }
            HudController.Prompt = _nearest != null && !_nearest.Occupied && !_player.InVehicle ? "USE: enter jeep" : null;
            if (_nearest != null && (TouchControls.InteractPressed || Input.GetKeyDown(KeyCode.F)))
            {
                if (!_nearest.Occupied && !_player.InVehicle) _nearest.TryEnter(_player);
            }
        }
    }
}
