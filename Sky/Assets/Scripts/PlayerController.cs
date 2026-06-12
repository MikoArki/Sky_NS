using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float speed = 1000f;       // Forward force multiplier
    [SerializeField] private float turnSpeed = 150f;     // Steer torque multiplier
    [SerializeField] private LayerMask groundLayer;      // Ground layer mask for linecast
    [SerializeField] private float gripAmount = 5f;      // How quickly velocity aligns with the facing direction (higher = more responsive turning)
    [SerializeField] private float airSpinSpeed = 360f;   // Rotation speed in the air (degrees/sec)
    [SerializeField] private float jumpForce = 7f;        // Upward jump impulse force
    
    [Header("Knockback Settings")]
    [SerializeField] private float knockbackDuration = 1.5f; // Time player cannot move
    [SerializeField] private float knockbackBackwardForce = 15f;
    [SerializeField] private float knockbackUpwardForce = 5f;

    private Rigidbody _rb;
    private Animator _animator;
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private bool _canMove = true;
    private bool _jumpRequested = false;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _animator = GetComponent<Animator>();
        
        // Find the actions from the new Input System (Project-wide Actions)
        if (InputSystem.actions != null)
        {
            _moveAction = InputSystem.actions.FindAction("Player/Move");
            _jumpAction = InputSystem.actions.FindAction("Player/Jump");
        }
    }

    private void OnEnable()
    {
        if (_moveAction != null)
            _moveAction.Enable();
        if (_jumpAction != null)
            _jumpAction.Enable();
    }

    private void OnDisable()
    {
        if (_moveAction != null)
            _moveAction.Disable();
        if (_jumpAction != null)
            _jumpAction.Disable();
    }

    private void Update()
    {
        if (!_canMove)
            return;

        // Read jump input in Update to avoid missing button presses in FixedUpdate
        if (_jumpAction != null)
        {
            if (_jumpAction.WasPressedThisFrame())
            {
                _jumpRequested = true;
            }
        }
        else
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                _jumpRequested = true;
            }
        }
    }

    private void FixedUpdate()
    {
        // Ground check using a raycast down
        bool isGrounded = Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 1.2f, groundLayer);
        Debug.DrawRay(transform.position + Vector3.up * 0.1f, Vector3.down * 1.2f, isGrounded ? Color.red : Color.green);
        
        // Update animator parameters if animator is present
        if (_animator != null)
        {
            float horizontalSpeed = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z).magnitude;
            _animator.SetFloat("playerSpeed", horizontalSpeed);
            _animator.SetBool("grounded", isGrounded);
        }

        // Prevent physical forces/collisions from adding residual spin
        _rb.angularVelocity = Vector3.zero;

        if (!_canMove)
            return;

        Vector2 moveInput = Vector2.zero;
        if (_moveAction != null)
        {
            moveInput = _moveAction.ReadValue<Vector2>();
        }
        else
        {
            // Fallback to legacy inputs if actions are not set up
            moveInput.x = Input.GetAxis("Horizontal");
            moveInput.y = Input.GetAxis("Vertical");
        }

        if (isGrounded)
        {
            // --- GROUNDED MOVEMENT ---

            // 1. Steering: rotate player's transform cleanly around local Y-axis
            // Using Quaternion multiplication instead of reading eulerAngles prevents gimbal lock and flips!
            float turnAmount = moveInput.x * turnSpeed * Time.fixedDeltaTime;
            Quaternion turnRotation = Quaternion.Euler(0f, turnAmount, 0f);
            _rb.MoveRotation(_rb.rotation * turnRotation);

            // 2. Velocity Alignment (grip): align horizontal velocity direction with transform.forward
            Vector3 currentVelocity = _rb.linearVelocity;
            Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            float speedMagnitude = horizontalVelocity.magnitude;
            
            if (speedMagnitude > 0.1f)
            {
                float forwardDot = Vector3.Dot(horizontalVelocity.normalized, transform.forward);
                Vector3 targetDirection = forwardDot >= 0f ? transform.forward : -transform.forward;
                Vector3 targetVelocity = targetDirection * speedMagnitude;
                
                Vector3 alignedHorizontal = Vector3.Lerp(horizontalVelocity, targetVelocity, gripAmount * Time.fixedDeltaTime);
                _rb.linearVelocity = new Vector3(alignedHorizontal.x, currentVelocity.y, alignedHorizontal.z);
            }

            // 3. Jump Execution
            if (_jumpRequested)
            {
                _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                _jumpRequested = false;
            }
        }
        else
        {
            // --- AIRBORNE MOVEMENT ---

            // 1. Spinning: rotate player cleanly around local Y-axis quickly for air tricks/spins
            if (Mathf.Abs(moveInput.x) > 0.01f)
            {
                float spinAmount = moveInput.x * airSpinSpeed * Time.fixedDeltaTime;
                Quaternion spinRotation = Quaternion.Euler(0f, spinAmount, 0f);
                _rb.MoveRotation(_rb.rotation * spinRotation);
            }
            
            // Consume/reset the jump flag while airborne so it doesn't buffer for later
            _jumpRequested = false;
        }

        // Forward/Backward movement force (W/S or Up/Down arrows) - applied in both ground and air
        if (moveInput.y > 0.01f || moveInput.y < -0.01f)
        {
            float slopeMultiplier = isGrounded ? Mathf.Abs(Mathf.Cos(Mathf.Deg2Rad * transform.eulerAngles.y)) : 1.0f;
            _rb.AddForce(transform.forward * (moveInput.y * speed * slopeMultiplier * Time.fixedDeltaTime));
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Check if hit object is tagged "Obstacle" or has an Obstacle component
        bool isObstacle = collision.gameObject.CompareTag("Obstacle") || 
                           collision.collider.CompareTag("Obstacle") ||
                           collision.gameObject.GetComponent<Obstacle>() != null;

        if (isObstacle)
        {
            ApplyKnockback();
        }
    }

    public void ApplyKnockback()
    {
        if (!_canMove) return; // Prevent multiple consecutive knockbacks

        _canMove = false;
        _jumpRequested = false; // Reset jump state on knockback
        
        // Zero out current velocity for crisp knockback feel
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        // Apply knockback opposite to forward direction with an upward pop
        Vector3 knockbackDir = -transform.forward * knockbackBackwardForce + Vector3.up * knockbackUpwardForce;
        _rb.AddForce(knockbackDir, ForceMode.Impulse);

        Debug.Log("Obstacle collision! Player knocked back.");

        // Disable movement briefly
        Invoke(nameof(EnableMovement), knockbackDuration);
    }

    private void EnableMovement()
    {
        _canMove = true;
    }

    // Trigger detection for Race Loops (Start, Penalty, Finish)
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("StartTrigger"))
        {
            if (RaceManager.Instance != null)
                RaceManager.Instance.StartRace();
        }
        else if (other.CompareTag("PenaltyTrigger"))
        {
            if (RaceManager.Instance != null)
            {
                RaceManager.Instance.AddPenalty();
                // Deactivate penalty trigger so it can't be triggered repeatedly in one run
                other.gameObject.SetActive(false);
            }
        }
        else if (other.CompareTag("FinishTrigger"))
        {
            if (RaceManager.Instance != null)
                RaceManager.Instance.FinishRace();
        }
    }
}
