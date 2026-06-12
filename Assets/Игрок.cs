using UnityEngine;

public class UltraKillRealistic : MonoBehaviour
{
    [Header("=== ДВИЖЕНИЕ ===")]
    public float walkSpeed = 15f;
    public float sprintSpeed = 38f;
    public float airControl = 0.95f;
    public bool canSprintInAir = true;

    [Header("=== ПРЫЖКИ ===")]
    public float jumpForce = 22f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.1f;
    public int maxJumps = 3;
    public float gravityScale = 3.2f;

    [Header("=== ДЭШ ===")]
    public float dashForce = 60f;
    public float dashDuration = 0.16f;
    public float dashCooldown = 0.4f;
    public bool canDashInAir = true;

    [Header("=== КАМЕРА ===")]
    public Camera playerCamera;
    public float mouseSensitivity = 2.5f;
    public bool invertY = false;
    public float fovIncrease = 18f;
    public float cameraTiltAmount = 8f;
    public float tiltSpeed = 10f;
    public float sprintTiltMultiplier = 1.5f;
    public float dashTiltMultiplier = 2f;

    [Header("=== ЭФФЕКТЫ БЕГА ===")]
    public float sprintFOVSpeed = 8f;
    public float sprintBobSpeed = 14f;
    public float sprintBobAmount = 0.08f;
    public float walkBobSpeed = 8f;
    public float walkBobAmount = 0.04f;

    private Rigidbody rb;
    private Vector3 moveInput;
    private bool isGrounded;
    private int jumpsLeft;
    private float coyoteTimer;
    private float jumpBufferTimer;
    
    private float xRotation;
    private float defaultFOV;
    private float currentTilt;
    private float currentFOV;
    
    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private Vector3 dashDir;
    
    private float currentSpeed;
    private float bobTimer;
    private Vector3 originalCameraPos;
    private float currentMoveSpeed;
    private bool isSprinting;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        
        if (playerCamera == null) 
            playerCamera = Camera.main;
        
        defaultFOV = playerCamera.fieldOfView;
        currentFOV = defaultFOV;
        jumpsLeft = maxJumps;
        originalCameraPos = playerCamera.transform.localPosition;
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        CameraMovement();
        InputHandler();
        UpdateTimers();
        
        currentSpeed = rb.velocity.magnitude;
        
        if (!isDashing && !isGrounded && rb.velocity.y < 0)
            rb.velocity += Vector3.down * gravityScale * Time.deltaTime;
        
        // СПРИНТ МОЖНО В ВОЗДУХЕ И НА ЗЕМЛЕ
        if (canSprintInAir)
        {
            isSprinting = Input.GetKey(KeyCode.LeftShift);
        }
        else
        {
            isSprinting = Input.GetKey(KeyCode.LeftShift) && isGrounded;
        }
    }

    void FixedUpdate()
    {
        GroundCheck();
        Movement();
        
        if (isDashing)
            DashMovement();
    }

    void CameraMovement()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * (invertY ? 1 : -1);
        
        xRotation = Mathf.Clamp(xRotation + mouseY, -90f, 90f);
        
        Quaternion targetRotation = Quaternion.Euler(xRotation, 0, currentTilt);
        playerCamera.transform.localRotation = targetRotation;
        
        transform.Rotate(Vector3.up * mouseX);
        
        float targetFOV = defaultFOV;
        
        if (isDashing)
            targetFOV = defaultFOV + fovIncrease * 1.8f;
        else if (isSprinting)
            targetFOV = defaultFOV + fovIncrease;
        else if (!isGrounded)
            targetFOV = defaultFOV + fovIncrease * 0.3f;
        
        currentFOV = Mathf.Lerp(currentFOV, targetFOV, Time.deltaTime * sprintFOVSpeed);
        playerCamera.fieldOfView = currentFOV;
        
        if (isGrounded && !isDashing && moveInput.magnitude > 0.1f)
        {
            float bobSpeed = isSprinting ? sprintBobSpeed : walkBobSpeed;
            float bobAmount = isSprinting ? sprintBobAmount : walkBobAmount;
            
            bobTimer += Time.deltaTime * bobSpeed * (currentSpeed / sprintSpeed);
            float bobY = Mathf.Sin(bobTimer) * bobAmount;
            playerCamera.transform.localPosition = new Vector3(0, originalCameraPos.y + bobY, originalCameraPos.z);
        }
        else
        {
            bobTimer = 0;
            playerCamera.transform.localPosition = Vector3.Lerp(playerCamera.transform.localPosition, originalCameraPos, Time.deltaTime * 10f);
        }
        
        float targetTilt = 0f;
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        
        if (isDashing)
        {
            float dashDirHorizontal = dashDir.x;
            targetTilt = -dashDirHorizontal * cameraTiltAmount * dashTiltMultiplier;
        }
        else if (isSprinting)
        {
            targetTilt = -horizontalInput * cameraTiltAmount * sprintTiltMultiplier;
        }
        else if (isGrounded && currentSpeed > walkSpeed)
        {
            targetTilt = -horizontalInput * cameraTiltAmount * 0.7f;
        }
        else if (Mathf.Abs(horizontalInput) > 0.1f)
        {
            targetTilt = -horizontalInput * cameraTiltAmount * 0.4f;
        }
        
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSpeed);
    }

    void InputHandler()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");
        moveInput = new Vector3(x, 0, z).normalized;
        
        if (Input.GetKeyDown(KeyCode.Space))
            jumpBufferTimer = jumpBuffer;
        
        if (jumpBufferTimer > 0 && (isGrounded || coyoteTimer > 0) && !isDashing)
        {
            Jump();
            jumpBufferTimer = 0;
            coyoteTimer = 0;
        }
        else if (jumpBufferTimer > 0 && jumpsLeft > 0 && !isGrounded && !isDashing)
        {
            Jump();
            jumpsLeft--;
            jumpBufferTimer = 0;
        }
        
        if (Input.GetKeyDown(KeyCode.Q) && dashCooldownTimer <= 0 && !isDashing && (isGrounded || canDashInAir))
        {
            StartDash();
        }
    }

    void GroundCheck()
    {
        RaycastHit hit;
        bool wasGrounded = isGrounded;
        isGrounded = Physics.Raycast(transform.position + Vector3.up * 0.15f, Vector3.down, out hit, 0.3f);
        
        if (isGrounded && !wasGrounded)
        {
            jumpsLeft = maxJumps;
            coyoteTimer = coyoteTime;
        }
    }

    void Movement()
    {
        if (isDashing) return;
        
        // ВЫБОР СКОРОСТИ - СПРИНТ ВСЕГДА ЕСЛИ ЗАЖАТ SHIFT
        if (isSprinting)
        {
            currentMoveSpeed = sprintSpeed;
        }
        else
        {
            currentMoveSpeed = walkSpeed;
        }
        
        Vector3 moveDirection = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
        
        if (isGrounded)
        {
            if (moveInput.magnitude > 0.1f)
            {
                Vector3 targetVelocity = moveDirection * currentMoveSpeed;
                rb.velocity = new Vector3(targetVelocity.x, rb.velocity.y, targetVelocity.z);
            }
            else
            {
                rb.velocity = new Vector3(0, rb.velocity.y, 0);
            }
        }
        else
        {
            // В ВОЗДУХЕ ТОЖЕ МОЖНО СПРИНТИТЬ
            float airSpeed = currentMoveSpeed * airControl;
            if (moveInput.magnitude > 0.1f)
            {
                Vector3 targetVelocity = moveDirection * airSpeed;
                Vector3 newVel = rb.velocity + new Vector3(targetVelocity.x, 0, targetVelocity.z);
                
                Vector3 flatVel = new Vector3(newVel.x, 0, newVel.z);
                if (flatVel.magnitude > airSpeed)
                {
                    flatVel = flatVel.normalized * airSpeed;
                    newVel = new Vector3(flatVel.x, newVel.y, flatVel.z);
                }
                
                rb.velocity = newVel;
            }
        }
    }

    void Jump()
    {
        rb.velocity = new Vector3(rb.velocity.x, 0, rb.velocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        currentTilt += Random.Range(-3f, 3f);
    }

    void StartDash()
    {
        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        
        Vector3 inputDir = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
        dashDir = moveInput.magnitude > 0.1f ? inputDir : transform.forward;
        rb.velocity = dashDir * dashForce;
        
        rb.useGravity = false;
        currentFOV = defaultFOV + fovIncrease * 2f;
    }

    void DashMovement()
    {
        rb.velocity = dashDir * dashForce;
        
        dashTimer -= Time.fixedDeltaTime;
        if (dashTimer <= 0)
        {
            isDashing = false;
            rb.useGravity = true;
        }
    }

    void UpdateTimers()
    {
        if (coyoteTimer > 0) 
            coyoteTimer -= Time.deltaTime;
        
        if (jumpBufferTimer > 0)
            jumpBufferTimer -= Time.deltaTime;
        
        if (dashCooldownTimer > 0)
            dashCooldownTimer -= Time.deltaTime;
    }

    void OnGUI()
    {
        GUIStyle bigFont = new GUIStyle();
        bigFont.fontSize = 32;
        bigFont.fontStyle = FontStyle.Bold;
        
        GUIStyle style = new GUIStyle();
        style.fontSize = 20;
        
        if (isDashing)
            bigFont.normal.textColor = Color.cyan;
        else if (isSprinting)
            bigFont.normal.textColor = Color.red;
        else if (currentSpeed > walkSpeed)
            bigFont.normal.textColor = new Color(1f, 0.7f, 0.2f);
        else
            bigFont.normal.textColor = Color.white;
        
        float speedKmh = currentSpeed * 3.6f;
        GUI.Label(new Rect(20, 20, 300, 50), $"{speedKmh:F0} km/h", bigFont);
        
        style.normal.textColor = Color.yellow;
        GUI.Label(new Rect(20, 60, 300, 30), $"Speed: {currentSpeed:F1} / {currentMoveSpeed:F0}", style);
        
        style.normal.textColor = isDashing ? Color.cyan : new Color(0.9f, 0.9f, 0.9f);
        
        string state = "NORMAL";
        if (isDashing) state = "DASH";
        else if (isSprinting) state = "SPRINT";
        else if (!isGrounded) state = "AIRBORNE";
        
        GUI.Label(new Rect(20, 95, 300, 30), $"STYLE: {state}", style);
        GUI.Label(new Rect(20, 125, 300, 30), $"JUMPS: {jumpsLeft}/{maxJumps}", style);
        
        if (dashCooldownTimer > 0)
        {
            float cdPercent = dashCooldownTimer / dashCooldown;
            
            GUI.Box(new Rect(20, 170, 200, 8), "");
            GUI.Box(new Rect(20, 170, 200 * (1 - cdPercent), 8), "");
            
            style.normal.textColor = new Color(0.5f, 0.8f, 1f);
            GUI.Label(new Rect(20, 160, 300, 25), $"DASH: {(dashCooldownTimer):F1}s", style);
        }
        else
        {
            style.normal.textColor = Color.green;
            GUI.Label(new Rect(20, 160, 300, 25), "DASH: READY", style);
        }
        
        // ПОДСКАЗКА SHIFT
        style.fontSize = 16;
        if (isSprinting)
        {
            style.normal.textColor = Color.green;
            string location = isGrounded ? "GROUND" : "AIR";
            GUI.Label(new Rect(20, 210, 500, 30), $"▶▶ SPRINT ACTIVE! Speed: 38 ({location}) ◀◀", style);
        }
        else if (Input.GetKey(KeyCode.LeftShift))
        {
            style.normal.textColor = new Color(1f, 0.5f, 0f);
            GUI.Label(new Rect(20, 210, 400, 30), "⚠ Shift held but not moving? ⚠", style);
        }
        else
        {
            style.normal.textColor = Color.gray;
            GUI.Label(new Rect(20, 210, 350, 30), "Hold SHIFT to sprint (works in air too!)", style);
        }
        
        style.fontSize = 14;
        style.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(new Rect(20, Screen.height - 60, 550, 25), "WASD - Move | SHIFT - Sprint (AIR TOO!) | SPACE - Jump | Q - Dash", style);
    }
}