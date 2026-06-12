using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class UltraKillRealistic : MonoBehaviour
{
    [Header("=== ДВИЖЕНИЕ ===")]
    public float walkSpeed = 15f;
    public float sprintSpeed = 50f;
    public float airControl = 0.98f;
    public bool canSprintInAir = true;

    [Header("=== ПРЫЖКИ ===")]
    public float jumpForce = 25f;
    public float coyoteTime = 0.18f;
    public float jumpBuffer = 0.15f;
    public int maxAirJumps = 3;
    public float jumpCooldown = 1.2f;
    public float gravityScale = 3.8f;
    public float jumpPeakMultiplier = 0.8f;

    [Header("=== ОТТАЛКИВАНИЕ ОТ СТЕН ===")]
    public bool enableWallJump = true;
    public float wallJumpForce = 35f;
    public float wallJumpUpForce = 22f;
    public float wallSlideSpeed = 1.5f;
    public float wallDetectionDistance = 1.2f;
    public float wallJumpCooldown = 0.2f;
    public LayerMask wallLayer = ~0;

    [Header("=== ДЭШ ===")]
    public float dashForce = 75f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 0.4f;
    public bool canDashInAir = true;
    public int maxDashes = 3;
    public float dashResetDelay = 0.2f;
    public GameObject dashTrailPrefab;
    public Color dashColor = Color.cyan;

    [Header("=== СЛАЙД ===")]
    public bool enableSlide = true;
    public float slideForce = 55f;
    public float slideDuration = 0.35f;
    public float slideCooldown = 0.4f;

    [Header("=== КАМЕРА ===")]
    public Camera playerCamera;
    public float mouseSensitivity = 3.2f;
    public bool invertY = false;
    public float fovIncrease = 25f;
    public float cameraTiltAmount = 12f;
    public float tiltSpeed = 12f;
    public float sprintTiltMultiplier = 0.6f;
    public float dashTiltMultiplier = 1.8f;
    public float wallTiltAmount = 5f;
    public float slideTiltAmount = 10f;
    public float airTiltAmount = 3f;

    [Header("=== ЭФФЕКТЫ ===")]
    public float sprintFOVSpeed = 15f;
    public float sprintBobSpeed = 20f;
    public float sprintBobAmount = 0.1f;
    public float walkBobSpeed = 12f;
    public float walkBobAmount = 0.05f;
    public float dashFOVMultiplier = 1.6f;
    public float slideFOVMultiplier = 1.3f;

    private Rigidbody rb;
    private Vector3 moveInput;
    private bool isGrounded;
    private int airJumpsLeft;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float lastJumpTime;
    
    private float xRotation;
    private float defaultFOV;
    private float currentTilt;
    private float currentFOV;
    
    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private Vector3 dashDir;
    private int dashesLeft;
    private float lastDashTime;
    private TrailRenderer dashTrail;
    private GameObject currentTrail;
    private ParticleSystem dashParticles;
    
    private float currentSpeed;
    private float bobTimer;
    private Vector3 originalCameraPos;
    private float currentMoveSpeed;
    private bool isSprinting;
    private float lastLandTime;
    private float slideTimer;
    private float slideCooldownTimer;
    private bool isSliding;

    private bool isTouchingWall;
    private bool isWallSliding;
    private Vector3 wallNormal;
    private float wallJumpCooldownTimer;
    private bool hasWallLeft;
    private bool hasWallRight;
    private bool hasWallFront;
    private bool hasWallBack;

    private float[] styleRank = new float[5];
    private float styleMultiplier = 1f;
    private float styleTimer;
    private int killCount;
    private float lastDamageTime;
    private float speedFrenzyTimer;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        
        if (playerCamera == null) 
            playerCamera = Camera.main;
        
        defaultFOV = playerCamera.fieldOfView;
        currentFOV = defaultFOV;
        airJumpsLeft = maxAirJumps;
        dashesLeft = maxDashes;
        lastJumpTime = -jumpCooldown;
        originalCameraPos = playerCamera.transform.localPosition;
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        CameraMovement();
        InputHandler();
        UpdateTimers();
        CheckWalls();
        UpdateStyleSystem();
        
        currentSpeed = rb.velocity.magnitude;
        
        if (!isDashing && !isSliding && !isGrounded && rb.velocity.y < 0)
        {
            if (rb.velocity.y < -gravityScale)
                rb.velocity += Vector3.down * (gravityScale * 1.5f) * Time.deltaTime;
            else
                rb.velocity += Vector3.down * gravityScale * Time.deltaTime;
        }
        
        if (canSprintInAir)
            isSprinting = Input.GetKey(KeyCode.LeftShift) && !isSliding;
        else
            isSprinting = Input.GetKey(KeyCode.LeftShift) && isGrounded && !isSliding;
        
        if (currentSpeed > sprintSpeed * 0.8f)
        {
            speedFrenzyTimer += Time.deltaTime;
            if (speedFrenzyTimer > 0.5f)
                AddStylePoints(8 * Time.deltaTime);
        }
        else
        {
            speedFrenzyTimer = Mathf.Max(0, speedFrenzyTimer - Time.deltaTime);
        }
    }

    void FixedUpdate()
    {
        GroundCheck();
        Movement();
        WallSlide();
        SlideMovement();
        
        if (isDashing)
            DashMovement();
    }

    void UpdateStyleSystem()
    {
        styleTimer -= Time.deltaTime;
        
        if (styleTimer <= 0 && styleMultiplier > 1f)
        {
            styleMultiplier = Mathf.Max(1f, styleMultiplier - Time.deltaTime * 0.5f);
        }
        
        float totalStyle = 0;
        for (int i = 0; i < styleRank.Length; i++)
            totalStyle += styleRank[i];
        
        if (totalStyle > 80)
            styleMultiplier = Mathf.Min(3.5f, styleMultiplier + Time.deltaTime);
        else if (totalStyle > 40)
            styleMultiplier = Mathf.Min(2.5f, styleMultiplier + Time.deltaTime * 0.5f);
    }

    void AddStylePoints(float points)
    {
        styleTimer = 2.5f;
        styleRank[Random.Range(0, styleRank.Length)] += points * Time.deltaTime;
        for (int i = 0; i < styleRank.Length; i++)
            styleRank[i] = Mathf.Max(0, styleRank[i] - Time.deltaTime * 0.5f);
    }

    void CheckWalls()
    {
        if (!enableWallJump)
        {
            isTouchingWall = false;
            return;
        }

        Vector3[] checkPoints = new Vector3[]
        {
            transform.position + Vector3.up * 0.3f,
            transform.position + Vector3.up * 0.7f,
            transform.position + Vector3.up * 1.1f,
            transform.position + Vector3.up * 1.5f,
            transform.position + Vector3.up * 1.9f
        };

        hasWallLeft = CheckWallMultiPoint(checkPoints, -transform.right);
        hasWallRight = CheckWallMultiPoint(checkPoints, transform.right);
        hasWallFront = CheckWallMultiPoint(checkPoints, transform.forward);
        hasWallBack = CheckWallMultiPoint(checkPoints, -transform.forward);

        isTouchingWall = (hasWallLeft || hasWallRight || hasWallFront || hasWallBack) && !isGrounded && rb.velocity.y < 0;

        if (isTouchingWall)
        {
            if (hasWallLeft) wallNormal = transform.right;
            else if (hasWallRight) wallNormal = -transform.right;
            else if (hasWallFront) wallNormal = -transform.forward;
            else if (hasWallBack) wallNormal = transform.forward;
            
            if (isSprinting && !isWallSliding)
                AddStylePoints(12);
        }
    }

    bool CheckWallMultiPoint(Vector3[] points, Vector3 direction)
    {
        foreach (Vector3 point in points)
        {
            RaycastHit hit;
            if (Physics.Raycast(point, direction, out hit, wallDetectionDistance, wallLayer))
                return true;
        }
        return false;
    }

    void WallSlide()
    {
        if (!enableWallJump) return;
        
        isWallSliding = false;
        
        if (isTouchingWall && !isGrounded && rb.velocity.y < -1f)
        {
            Vector3 moveDir = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
            float dotProduct = Vector3.Dot(moveDir, -wallNormal);
            
            if (dotProduct > 0.1f)
            {
                isWallSliding = true;
                rb.velocity = new Vector3(rb.velocity.x, -wallSlideSpeed, rb.velocity.z);
                
                if (Input.GetKeyDown(KeyCode.Space))
                    AddStylePoints(30);
            }
        }
    }

    void SlideMovement()
    {
        if (!enableSlide) return;
        
        if (slideTimer > 0 && isSliding)
        {
            Vector3 slideDir = transform.forward;
            rb.velocity = new Vector3(slideDir.x * slideForce, Mathf.Max(rb.velocity.y, -5f), slideDir.z * slideForce);
            slideTimer -= Time.fixedDeltaTime;
            
            if (slideTimer <= 0)
            {
                isSliding = false;
                slideCooldownTimer = slideCooldown;
            }
        }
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
            targetFOV = defaultFOV + fovIncrease * dashFOVMultiplier;
        else if (isSliding)
            targetFOV = defaultFOV + fovIncrease * slideFOVMultiplier;
        else if (isSprinting)
            targetFOV = defaultFOV + fovIncrease;
        else if (!isGrounded)
            targetFOV = defaultFOV + fovIncrease * 0.4f;
        
        currentFOV = Mathf.Lerp(currentFOV, targetFOV, Time.deltaTime * sprintFOVSpeed);
        playerCamera.fieldOfView = currentFOV;
        
        if (isGrounded && !isDashing && !isSliding && moveInput.magnitude > 0.1f)
        {
            float bobSpeed = isSprinting ? sprintBobSpeed : walkBobSpeed;
            float bobAmount = isSprinting ? sprintBobAmount : walkBobAmount;
            
            bobTimer += Time.deltaTime * bobSpeed * (currentSpeed / sprintSpeed);
            float bobY = Mathf.Sin(bobTimer) * bobAmount;
            float bobX = Mathf.Sin(bobTimer * 1.5f) * (bobAmount * 0.5f);
            playerCamera.transform.localPosition = new Vector3(bobX, originalCameraPos.y + bobY, originalCameraPos.z);
        }
        else
        {
            bobTimer = 0;
            playerCamera.transform.localPosition = Vector3.Lerp(playerCamera.transform.localPosition, originalCameraPos, Time.deltaTime * 12f);
        }
        
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        float verticalInput = Input.GetAxisRaw("Vertical");
        
        float targetTilt = 0f;
        
        if (isDashing)
        {
            targetTilt = -horizontalInput * cameraTiltAmount * dashTiltMultiplier;
            targetTilt += -verticalInput * cameraTiltAmount * 0.5f;
        }
        else if (isSliding)
        {
            targetTilt = horizontalInput * slideTiltAmount;
        }
        else if (isWallSliding)
        {
            float wallSide = hasWallLeft ? 1f : (hasWallRight ? -1f : 0f);
            targetTilt = wallSide * wallTiltAmount;
        }
        else if (isSprinting)
        {
            targetTilt = -horizontalInput * cameraTiltAmount * sprintTiltMultiplier;
        }
        else if (!isGrounded)
        {
            targetTilt = -horizontalInput * airTiltAmount * 0.5f;
        }
        else if (Mathf.Abs(horizontalInput) > 0.1f)
        {
            targetTilt = -horizontalInput * cameraTiltAmount * 0.5f;
        }
        
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSpeed);
    }

    void InputHandler()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");
        moveInput = new Vector3(x, 0, z).normalized;
        
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferTimer = jumpBuffer;
        }
        
        float timeSinceLastJump = Time.time - lastJumpTime;
        bool canJumpNow = timeSinceLastJump >= jumpCooldown;
        
        if (jumpBufferTimer > 0 && canJumpNow && !isDashing && wallJumpCooldownTimer <= 0)
        {
            if (isGrounded)
            {
                Jump(Vector3.up);
                jumpBufferTimer = 0;
                airJumpsLeft = maxAirJumps;
                AddStylePoints(15);
            }
            else if (isWallSliding)
            {
                WallJump();
                jumpBufferTimer = 0;
                wallJumpCooldownTimer = wallJumpCooldown;
                airJumpsLeft = maxAirJumps;
                AddStylePoints(35);
            }
            else if (airJumpsLeft > 0)
            {
                Jump(Vector3.up);
                jumpBufferTimer = 0;
                airJumpsLeft--;
                AddStylePoints(10);
            }
        }
        
        if (Input.GetKeyDown(KeyCode.Q) && dashCooldownTimer <= 0 && !isDashing && dashesLeft > 0)
        {
            StartDash();
            AddStylePoints(25);
        }
        
        if (enableSlide && Input.GetKeyDown(KeyCode.LeftControl) && !isSliding && slideCooldownTimer <= 0 && isGrounded && currentSpeed > walkSpeed)
        {
            StartSlide();
            AddStylePoints(20);
        }
    }

    void GroundCheck()
    {
        bool wasGrounded = isGrounded;
        isGrounded = false;
        
        RaycastHit hit;
        if (Physics.SphereCast(transform.position, 0.5f, Vector3.down, out hit, 0.3f))
        {
            isGrounded = true;
        }
        
        if (isGrounded && !wasGrounded)
        {
            airJumpsLeft = maxAirJumps;
            coyoteTimer = coyoteTime;
            dashesLeft = maxDashes;
            lastLandTime = Time.time;
            AddStylePoints(8);
            
            float landSpeed = rb.velocity.magnitude;
            if (landSpeed > sprintSpeed * 0.7f)
                AddStylePoints(15);
        }
        
        if (!isGrounded)
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }
    }

    void Movement()
    {
        if (isDashing || isSliding) return;
        
        if (isSprinting)
            currentMoveSpeed = sprintSpeed;
        else
            currentMoveSpeed = walkSpeed;
        
        Vector3 moveDirection = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
        
        if (isGrounded)
        {
            if (moveInput.magnitude > 0.1f)
            {
                rb.velocity = new Vector3(moveDirection.x * currentMoveSpeed, rb.velocity.y, moveDirection.z * currentMoveSpeed);
            }
            else
            {
                rb.velocity = new Vector3(0, rb.velocity.y, 0);
            }
        }
        else
        {
            float airSpeed = currentMoveSpeed * airControl;
            if (moveInput.magnitude > 0.1f)
            {
                Vector3 targetVel = moveDirection * airSpeed;
                rb.velocity += new Vector3(targetVel.x, 0, targetVel.z);
                
                Vector3 flatVel = new Vector3(rb.velocity.x, 0, rb.velocity.z);
                if (flatVel.magnitude > airSpeed)
                {
                    flatVel = flatVel.normalized * airSpeed;
                    rb.velocity = new Vector3(flatVel.x, rb.velocity.y, flatVel.z);
                }
            }
        }
    }

    void Jump(Vector3 direction)
    {
        rb.velocity = new Vector3(rb.velocity.x, 0, rb.velocity.z);
        rb.AddForce(direction * jumpForce, ForceMode.Impulse);
        lastJumpTime = Time.time;
        
        Vector3 jumpShake = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.3f, 0.3f), 0);
        playerCamera.transform.localPosition += jumpShake;
        Invoke(nameof(ResetCameraShake), 0.05f);
    }

    void WallJump()
    {
        rb.velocity = Vector3.zero;
        Vector3 jumpDirection = (wallNormal * wallJumpForce) + (Vector3.up * wallJumpUpForce);
        rb.AddForce(jumpDirection, ForceMode.Impulse);
        lastJumpTime = Time.time;
        
        Vector3 jumpShake = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 0.5f), 0);
        playerCamera.transform.localPosition += jumpShake;
        Invoke(nameof(ResetCameraShake), 0.07f);
    }

    void StartDash()
    {
        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        dashesLeft--;
        lastDashTime = Time.time;
        
        Vector3 inputDir = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
        dashDir = moveInput.magnitude > 0.1f ? inputDir : transform.forward;
        rb.velocity = dashDir * dashForce;
        
        rb.useGravity = false;
        currentFOV = defaultFOV + fovIncrease * dashFOVMultiplier;
        
        CreateDashEffect();
        
        Invoke(nameof(ResetDash), dashResetDelay);
    }

    void CreateDashEffect()
    {
        if (dashTrailPrefab != null)
        {
            currentTrail = Instantiate(dashTrailPrefab, transform.position, transform.rotation);
            currentTrail.transform.SetParent(transform);
            
            TrailRenderer trail = currentTrail.GetComponent<TrailRenderer>();
            if (trail != null)
            {
                trail.startColor = dashColor;
                trail.endColor = new Color(dashColor.r, dashColor.g, dashColor.b, 0);
            }
            
            Destroy(currentTrail, dashDuration + 0.1f);
        }
        
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.transform.localScale = Vector3.one * 0.5f;
        flash.transform.position = transform.position + Vector3.up * 0.5f;
        flash.GetComponent<Renderer>().material = new Material(Shader.Find("Standard"));
        flash.GetComponent<Renderer>().material.color = dashColor;
        flash.GetComponent<Renderer>().material.EnableKeyword("_EMISSION");
        flash.GetComponent<Renderer>().material.SetColor("_EmissionColor", dashColor);
        Destroy(flash, 0.1f);
        
        GameObject lightObj = new GameObject("DashLight");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = 5f;
        light.range = 4f;
        light.color = dashColor;
        lightObj.transform.position = transform.position;
        Destroy(lightObj, 0.15f);
        
        Vector3 shake = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.2f, 0.2f), 0);
        playerCamera.transform.localPosition += shake;
        Invoke(nameof(ResetCameraShake), 0.08f);
    }

    void ResetDash()
    {
        if (isGrounded || dashCooldownTimer <= 0)
            dashesLeft = maxDashes;
    }

    void ResetCameraShake()
    {
        playerCamera.transform.localPosition = originalCameraPos;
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

    void StartSlide()
    {
        isSliding = true;
        slideTimer = slideDuration;
        
        Vector3 slideDir = transform.forward;
        rb.velocity = new Vector3(slideDir.x * slideForce, Mathf.Max(rb.velocity.y, -3f), slideDir.z * slideForce);
        
        currentFOV = defaultFOV + fovIncrease * slideFOVMultiplier;
    }

    void UpdateTimers()
    {
        if (dashCooldownTimer > 0)
            dashCooldownTimer -= Time.deltaTime;
        
        if (wallJumpCooldownTimer > 0)
            wallJumpCooldownTimer -= Time.deltaTime;
        
        if (slideCooldownTimer > 0)
            slideCooldownTimer -= Time.deltaTime;
    }

    void OnGUI()
    {
        GUIStyle bigFont = new GUIStyle();
        bigFont.fontSize = 40;
        bigFont.fontStyle = FontStyle.Bold;
        
        GUIStyle style = new GUIStyle();
        style.fontSize = 26;
        style.fontStyle = FontStyle.Bold;
        
        GUIStyle smallStyle = new GUIStyle();
        smallStyle.fontSize = 18;
        smallStyle.fontStyle = FontStyle.Bold;
        
        float speedKmh = currentSpeed * 3.6f;
        
        if (isDashing)
            bigFont.normal.textColor = Color.cyan;
        else if (isSliding)
            bigFont.normal.textColor = Color.yellow;
        else if (isWallSliding)
            bigFont.normal.textColor = Color.magenta;
        else if (isSprinting)
            bigFont.normal.textColor = Color.red;
        else if (currentSpeed > walkSpeed)
            bigFont.normal.textColor = new Color(1f, 0.5f, 0f);
        else
            bigFont.normal.textColor = Color.white;
        
        GUI.Label(new Rect(20, 20, 350, 60), $"{speedKmh:F0} KM/H", bigFont);
        
        style.normal.textColor = new Color(1f, 0.8f, 0.2f);
        GUI.Label(new Rect(20, 70, 350, 40), $"⚡ {currentSpeed:F0} / {currentMoveSpeed:F0} ⚡", style);
        
        string state = "NORMAL";
        Color stateColor = Color.white;
        
        if (isDashing)
        {
            state = "D A S H";
            stateColor = Color.cyan;
        }
        else if (isSliding)
        {
            state = "S L I D E";
            stateColor = Color.yellow;
        }
        else if (isWallSliding)
        {
            state = "W A L L   S L I D E";
            stateColor = Color.magenta;
        }
        else if (isSprinting)
        {
            state = "S P R I N T";
            stateColor = Color.red;
        }
        else if (!isGrounded)
        {
            state = "A I R B O R N E";
            stateColor = new Color(0.4f, 0.8f, 1f);
        }
        
        style.normal.textColor = stateColor;
        GUI.Label(new Rect(20, 115, 400, 35), state, style);
        
        float styleValue = 0;
        for (int i = 0; i < styleRank.Length; i++)
            styleValue += styleRank[i];
        
        string rankText = "";
        if (styleValue > 80) rankText = "ULTRAKILL";
        else if (styleValue > 60) rankText = "SICK";
        else if (styleValue > 40) rankText = "BRUTAL";
        else if (styleValue > 20) rankText = "STYLISH";
        else rankText = "BASIC";
        
        style.normal.textColor = new Color(1f, 0.9f, 0.3f);
        GUI.Label(new Rect(20, 155, 350, 35), $"STYLE: {rankText} x{styleMultiplier:F1}", style);
        
        smallStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        
        for (int i = 0; i < maxDashes; i++)
        {
            Color dashColorUI = (i < dashesLeft) ? Color.cyan : new Color(0.3f, 0.3f, 0.3f);
            smallStyle.normal.textColor = dashColorUI;
            GUI.Label(new Rect(20 + i * 35, 205, 30, 30), "✦", smallStyle);
        }
        
        smallStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 235, 200, 25), $"JUMPS: {airJumpsLeft}/{maxAirJumps}", smallStyle);
        
        if (dashCooldownTimer > 0)
        {
            float cdPercent = dashCooldownTimer / dashCooldown;
            GUI.Box(new Rect(20, 275, 250, 6), "");
            GUI.Box(new Rect(20, 275, 250 * (1 - cdPercent), 6), "");
            smallStyle.normal.textColor = new Color(0.5f, 0.8f, 1f);
            GUI.Label(new Rect(20, 265, 300, 25), $"DASH: {dashCooldownTimer:F1}s", smallStyle);
        }
        
        smallStyle.normal.textColor = isGrounded ? Color.green : new Color(1f, 0.5f, 0f);
        GUI.Label(new Rect(20, 295, 200, 25), isGrounded ? "🟢 ON GROUND" : "🟠 IN AIR", smallStyle);
        
        if (isWallSliding)
        {
            smallStyle.normal.textColor = Color.magenta;
            smallStyle.fontSize = 20;
            GUI.Label(new Rect(Screen.width / 2 - 150, Screen.height - 120, 300, 40), "🔥 WALL SLIDE → SPACE TO BOUNCE! 🔥", smallStyle);
            smallStyle.fontSize = 18;
        }
        
        if (dashesLeft < maxDashes && !isDashing && dashCooldownTimer <= 0 && isGrounded)
        {
            smallStyle.normal.textColor = Color.green;
            smallStyle.fontSize = 14;
            GUI.Label(new Rect(20, Screen.height - 100, 250, 25), "✦ DASHES RESTORED! ✦", smallStyle);
        }
        
        smallStyle.fontSize = 14;
        smallStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
        GUI.Label(new Rect(20, Screen.height - 60, 700, 25), 
            "WASD | SHIFT Sprint | SPACE Jump/Wall Jump | Q Dash | CTRL Slide | 🔥 DASH HAS TRAIL & LIGHT EFFECTS 🔥", smallStyle);
    }
}