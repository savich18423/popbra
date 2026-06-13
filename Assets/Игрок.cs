using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class UltraKillRealistic : MonoBehaviour
{
    [Header("=== ДВИЖЕНИЕ ===")]
    public float walkSpeed = 15f;
    public float sprintSpeed = 50f;
    public float airControl = 0.98f;
    public bool canSprintInAir = false;

    [Header("=== ПРЫЖКИ ===")]
    public float jumpForce = 25f;
    public float coyoteTime = 0.18f;
    public float jumpBuffer = 0.15f;
    public int maxAirJumps = 3;
    public float gravityScale = 3.8f;
    public float jumpCooldown = 1.2f;

    [Header("=== ОТТАЛКИВАНИЕ ОТ СТЕН ===")]
    public bool enableWallJump = true;
    public float wallJumpForce = 35f;
    public float wallJumpUpForce = 22f;
    public float wallSlideSpeed = 1.5f;
    public float wallDetectionDistance = 1.2f;
    public float wallJumpCooldown = 0.2f;
    public LayerMask wallLayer = ~0;

    [Header("=== ДЭШ ===")]
    public float dashForce = 85f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 0.45f;
    public bool canDashInAir = true;
    public int maxDashes = 3;
    public float dashResetDelay = 0.2f;
    public float dashAirControl = 0.5f;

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

    [Header("=== ЗДОРОВЬЕ ===")]
    public int maxHealth = 100;
    public int currentHealth;
    public float invincibilityTime = 1f;
    public Slider healthSlider;
    public TextMeshProUGUI healthTextPro;
    public Color healthColor = Color.red;

    private Rigidbody rb;
    private Vector3 moveInput;
    private bool isGrounded;
    private int airJumpsLeft;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float lastJumpTime;
    private bool hasJumpedThisFrame;
    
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
    private bool isDashingAirborne;
    
    private float currentSpeed;
    private float bobTimer;
    private Vector3 originalCameraPos;
    private float currentMoveSpeed;
    private bool isSprinting;
    private float lastLandTime;
    private float slideTimer;
    private float slideCooldownTimer;
    private bool isSliding;
    private bool canJumpAfterDash = true;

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
    private float speedFrenzyTimer;
    private bool isJumping;
    private float invincibilityTimerHealth;
    private bool isDead;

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
        currentHealth = maxHealth;
        invincibilityTimerHealth = 0f;
        isDead = false;
        
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
            if (healthSlider.fillRect != null && healthSlider.fillRect.GetComponent<Image>() != null)
                healthSlider.fillRect.GetComponent<Image>().color = healthColor;
        }
        
        if (healthTextPro != null)
        {
            healthTextPro.text = $"{currentHealth}/{maxHealth}";
            healthTextPro.color = healthColor;
        }
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (isDead) return;
        
        CameraMovement();
        InputHandler();
        UpdateTimers();
        CheckWalls();
        UpdateStyleSystem();
        
        if (invincibilityTimerHealth > 0)
        {
            invincibilityTimerHealth -= Time.deltaTime;
        }
        
        currentSpeed = rb.velocity.magnitude;
        
        if (!isDashing && !isSliding && !isGrounded && rb.velocity.y < 0)
        {
            if (rb.velocity.y < -gravityScale)
                rb.velocity += Vector3.down * (gravityScale * 1.5f) * Time.deltaTime;
            else
                rb.velocity += Vector3.down * gravityScale * Time.deltaTime;
        }
        
        if (canSprintInAir)
            isSprinting = Input.GetKey(KeyCode.LeftShift) && !isSliding && !isJumping;
        else
            isSprinting = Input.GetKey(KeyCode.LeftShift) && isGrounded && !isSliding && !isJumping;
        
        if (currentSpeed > sprintSpeed * 0.8f && isSprinting)
        {
            speedFrenzyTimer += Time.deltaTime;
            if (speedFrenzyTimer > 0.5f)
                AddStylePoints(8 * Time.deltaTime);
        }
        else
        {
            speedFrenzyTimer = Mathf.Max(0, speedFrenzyTimer - Time.deltaTime);
        }
        
        if (isGrounded && rb.velocity.y <= 0.1f)
        {
            isJumping = false;
        }
    }

    public void TakeDamage(int damage)
    {
        if (invincibilityTimerHealth > 0) return;
        if (isDead) return;

        currentHealth -= damage;
        invincibilityTimerHealth = invincibilityTime;

        if (healthSlider != null)
        {
            healthSlider.value = currentHealth;
        }
        
        if (healthTextPro != null)
        {
            healthTextPro.text = $"{currentHealth}/{maxHealth}";
        }

        Debug.Log($"❤️ ПОЛУЧЕН УРОН: {damage} | HP: {currentHealth}/{maxHealth} ❤️");

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        Debug.Log("💀 ИГРОК УМЕР! 💀");
    }

    void FixedUpdate()
    {
        if (isDead) return;
        
        bool wasGrounded = isGrounded;
        GroundCheck();
        
        if (isGrounded && !wasGrounded && !hasJumpedThisFrame)
        {
            airJumpsLeft = maxAirJumps;
            dashesLeft = maxDashes;
            lastLandTime = Time.time;
            AddStylePoints(8);
            isJumping = false;
        }
        
        Movement();
        WallSlide();
        SlideMovement();
        
        if (isDashing)
            DashMovement();
        
        hasJumpedThisFrame = false;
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
        
        if (isTouchingWall && !isGrounded && rb.velocity.y < -1f && !isJumping)
        {
            Vector3 moveDir = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
            float dotProduct = Vector3.Dot(moveDir, -wallNormal);
            
            if (dotProduct > 0.1f)
            {
                isWallSliding = true;
                rb.velocity = new Vector3(rb.velocity.x, -wallSlideSpeed, rb.velocity.z);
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
        else if (isSprinting && isGrounded)
            targetFOV = defaultFOV + fovIncrease;
        else if (!isGrounded)
            targetFOV = defaultFOV + fovIncrease * 0.4f;
        
        currentFOV = Mathf.Lerp(currentFOV, targetFOV, Time.deltaTime * sprintFOVSpeed);
        playerCamera.fieldOfView = currentFOV;
        
        if (isGrounded && !isDashing && !isSliding && moveInput.magnitude > 0.1f && !isJumping)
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
        else if (isSprinting && isGrounded)
        {
            targetTilt = -horizontalInput * cameraTiltAmount * sprintTiltMultiplier;
        }
        else if (!isGrounded)
        {
            targetTilt = -horizontalInput * airTiltAmount * 0.5f;
        }
        else if (Mathf.Abs(horizontalInput) > 0.1f && isGrounded)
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
            if (isGrounded && !isJumping)
            {
                Jump(Vector3.up);
                jumpBufferTimer = 0;
                airJumpsLeft = maxAirJumps;
                AddStylePoints(15);
                hasJumpedThisFrame = true;
                isJumping = true;
            }
            else if (isWallSliding && enableWallJump)
            {
                WallJump();
                jumpBufferTimer = 0;
                wallJumpCooldownTimer = wallJumpCooldown;
                airJumpsLeft = maxAirJumps;
                AddStylePoints(35);
                hasJumpedThisFrame = true;
                isJumping = true;
            }
            else if (airJumpsLeft > 0 && !isGrounded)
            {
                Jump(Vector3.up);
                jumpBufferTimer = 0;
                airJumpsLeft--;
                AddStylePoints(10);
                hasJumpedThisFrame = true;
                isJumping = true;
            }
        }
        
        if (Input.GetKeyDown(KeyCode.Q) && dashCooldownTimer <= 0 && !isDashing && dashesLeft > 0)
        {
            StartDash();
            AddStylePoints(25);
        }
        
        if (enableSlide && Input.GetKeyDown(KeyCode.LeftControl) && !isSliding && slideCooldownTimer <= 0 && isGrounded && currentSpeed > walkSpeed && !isJumping)
        {
            StartSlide();
            AddStylePoints(20);
        }
    }

    void GroundCheck()
    {
        isGrounded = false;
        
        RaycastHit hit;
        if (Physics.SphereCast(transform.position, 0.5f, Vector3.down, out hit, 0.3f))
        {
            isGrounded = true;
        }
        
        if (!isGrounded)
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }
    }

    void Movement()
    {
        if (isDashing || isSliding) return;
        
        if (isSprinting && isGrounded)
            currentMoveSpeed = sprintSpeed;
        else
            currentMoveSpeed = walkSpeed;
        
        Vector3 moveDirection = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
        
        if (isGrounded)
        {
            if (moveInput.magnitude > 0.1f && !isJumping)
            {
                rb.velocity = new Vector3(moveDirection.x * currentMoveSpeed, rb.velocity.y, moveDirection.z * currentMoveSpeed);
            }
            else if (!isJumping)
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
        isDashingAirborne = !isGrounded;
        
        Vector3 inputDir = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
        dashDir = moveInput.magnitude > 0.1f ? inputDir : transform.forward;
        
        float dashPower = dashForce;
        if (isWallSliding)
            dashPower = dashForce * 1.3f;
        
        rb.velocity = dashDir * dashPower;
        
        rb.useGravity = false;
        currentFOV = defaultFOV + fovIncrease * dashFOVMultiplier;
        
        CreateDashEffect();
        
        Invoke(nameof(ResetDash), dashResetDelay);
    }

    void CreateDashEffect()
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.transform.localScale = Vector3.one * 0.6f;
        flash.transform.position = transform.position + Vector3.up * 0.5f;
        Destroy(flash.GetComponent<Collider>());
        flash.GetComponent<Renderer>().material = new Material(Shader.Find("Standard"));
        flash.GetComponent<Renderer>().material.color = Color.cyan;
        flash.GetComponent<Renderer>().material.EnableKeyword("_EMISSION");
        flash.GetComponent<Renderer>().material.SetColor("_EmissionColor", Color.cyan);
        Destroy(flash, 0.08f);
        
        GameObject lightObj = new GameObject("DashLight");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = 6f;
        light.range = 5f;
        light.color = Color.cyan;
        lightObj.transform.position = transform.position;
        Destroy(lightObj, 0.12f);
        
        Vector3 shake = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.3f, 0.3f), 0);
        playerCamera.transform.localPosition += shake;
        Invoke(nameof(ResetCameraShake), 0.08f);
    }

    void ResetDash()
    {
        if (isGrounded)
            dashesLeft = maxDashes;
    }

    void ResetCameraShake()
    {
        playerCamera.transform.localPosition = originalCameraPos;
    }

    void DashMovement()
    {
        if (isDashingAirborne)
        {
            Vector3 inputDir = (transform.right * moveInput.x + transform.forward * moveInput.z).normalized;
            if (moveInput.magnitude > 0.1f)
            {
                Vector3 airControlDir = Vector3.Lerp(dashDir, inputDir, dashAirControl * Time.deltaTime * 10f);
                dashDir = airControlDir.normalized;
            }
        }
        
        rb.velocity = dashDir * dashForce;
        
        dashTimer -= Time.fixedDeltaTime;
        if (dashTimer <= 0)
        {
            isDashing = false;
            rb.useGravity = true;
            
            if (!isGrounded && rb.velocity.y < 0)
            {
                rb.velocity = new Vector3(rb.velocity.x, Mathf.Max(rb.velocity.y, -5f), rb.velocity.z);
            }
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
        
        if (coyoteTimer > 0)
            coyoteTimer -= Time.deltaTime;
        
        if (jumpBufferTimer > 0)
            jumpBufferTimer -= Time.deltaTime;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }

    public bool IsDead()
    {
        return isDead;
    }
}