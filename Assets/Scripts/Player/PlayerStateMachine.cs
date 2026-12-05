using System.Security.Cryptography.X509Certificates;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerStateMachine : MonoBehaviour
{
    [Header("Abilities")]
    public bool canDoubleJump = false;
    public bool canWallJump = false;

    [Header("Settings")]
    public GameObject playerParent;
    private bool birdOnBottom = false;
    private bool grounded = false;
    private bool facingRight = true;
    public Collider2D groundCollider;
    private float swapCooldown = 0;
    public Animator playerAnimator;
    public enum playerStates
    {
        BIRDONCATGROUNDED,
        BIRDONCATAIRBORN,
        CATONBIRDGROUNDED,
        CATONBIRDAIRBORN
    }
    public playerStates playerState = playerStates.BIRDONCATGROUNDED;
    public float playerSpeed = 3;
    public float flyingMultiplier = 0.85f;
    private bool usedDoubleJump = false;
    public float jumpVelocity = 5f;
    public float groundAccel = 80f;
    public float groundDecel = 120f;
    public float airAccel = 30f;
    public float airDecel = 15f;
    public float glideFallSpeed = 2.5f;
    public float glideSmoothing = 30f;
    public float wallSlideSpeed = 1f;
    public float wallJumpXSpeed = 4f;
    public float wallJumpYSpeed = 5f;
    public float wallJumpGracePeriod = 0.15f;
    public float jumpGracePeriod = 0.1f;
    public float birdBottomSpeedMultiplier = 0.6f;
    public Vector2 spawnPoint = new Vector2(-28.2f, 1.51f);
    public int health;
    public int maxHealth = 100;
    public float iFrame = 0.75f;
    public bool isInvincible = false;
    private bool wallGrab = false;
    private float wallJumpCoyoteTime;
    private float JumpCoyoteTime;
    private int lastWall;

    public Rigidbody2D playerRigidbody;
    private Collider2D playerCollider;
    private LayerMask groundLayer;
    private LayerMask spikeLayer;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerRigidbody = playerParent.GetComponent<Rigidbody2D>();
        playerCollider = playerParent.GetComponent<Collider2D>();
        groundLayer = LayerMask.GetMask("Ground");
        spikeLayer = LayerMask.GetMask("Spike");
        health = maxHealth;
    }

    // Update is called once per frame
    void Update()
    {
        SetPlayerVars();
        swapCooldown -= Time.deltaTime;

        if (Keyboard.current.kKey.wasPressedThisFrame && swapCooldown < 0)
        {
            birdOnBottom = !birdOnBottom;
            playerAnimator.SetBool("birdOnBottom", birdOnBottom);
            swapCooldown = 0.25f;
        }

        if (IsTouching(spikeLayer) || health <= 0)
        {
            playerParent.transform.position = spawnPoint;
            playerRigidbody.linearVelocity = Vector2.zero;
            SetState(playerStates.BIRDONCATGROUNDED);
            usedDoubleJump = false;
            health = 10;
        }

        handleStateTransitions();
        HandleStates();
    }

    public void KnockBack(Vector2 value)
    {
        playerRigidbody.AddForce(value,ForceMode2D.Impulse);
    }

    public void takeHit(int damage, float direction){
        Debug.Log("HEHEHEHEHHEHEHEHEHEHEHE");
        if(isInvincible) return;
        health -= damage;
        StartCoroutine(ActiveIFrames());
        KnockBack(new Vector2(10*direction,5));
        Debug.Log("Yoooo");

    }

    private IEnumerator ActiveIFrames()
    {
        isInvincible =true;
        yield return new WaitForSeconds(iFrame);
        isInvincible = false;
    }

    void handleStateTransitions()
    {
        if (birdOnBottom)
        {
            if (grounded)
            {
                if (playerState != playerStates.CATONBIRDGROUNDED)
                    SetState(playerStates.CATONBIRDGROUNDED);
            }
            else
            {
                if (playerState != playerStates.CATONBIRDAIRBORN)
                    SetState(playerStates.CATONBIRDAIRBORN);
            }
        }
        else
        {
            if (grounded)
            {
                if (playerState != playerStates.BIRDONCATGROUNDED)
                    SetState(playerStates.BIRDONCATGROUNDED);
            }
            else
            {
                if (playerState != playerStates.BIRDONCATAIRBORN)
                    SetState(playerStates.BIRDONCATAIRBORN);
            }
        }
    }

    void HandleStates()
    {
        switch (playerState)
        {
            case playerStates.BIRDONCATGROUNDED:
                playerAnimator.SetBool("Walking", move(playerSpeed, groundAccel, groundDecel));
                jump();
                break;
            case playerStates.CATONBIRDGROUNDED:
                playerAnimator.SetBool("Walking", move(playerSpeed, groundAccel, groundDecel));
                jump();
                break;

            case playerStates.BIRDONCATAIRBORN:
                if (canWallJump)
                {
                    HandleWall();
                }
                glide();
                jump();
                move(playerSpeed * flyingMultiplier, airAccel, airDecel);
                break;

            case playerStates.CATONBIRDAIRBORN:
                jump();
                move(playerSpeed * flyingMultiplier, airAccel, airDecel);
                break;
        }
    }

    private void SetPlayerVars()
    {
        bool touchingGround = groundCollider.IsTouchingLayers(groundLayer);
        if (grounded && !touchingGround)
        {
            playerAnimator.SetBool("Grounded", false);
        }
        else if (!grounded && touchingGround)
        {
            playerAnimator.SetBool("Grounded", true);
        }
        grounded = touchingGround;
        if (!grounded)
        {
            wallJumpCoyoteTime -= Time.deltaTime;
            JumpCoyoteTime -= Time.deltaTime;
        }
        else
        {
            wallJumpCoyoteTime = 0;
            JumpCoyoteTime = jumpGracePeriod;
        }

        if (grounded)
        {
            usedDoubleJump = false;
        }
        if (this.gameObject.GetComponent<Rigidbody2D>().linearVelocityY < -0.001)
        {
            playerAnimator.SetBool("Falling", true);
        }
        else
        {
            playerAnimator.SetBool("Falling", false);
        }
    }

    private void SetState(playerStates newState) { playerState = newState; }

    private bool IsTouching(LayerMask layer)
    {
        Bounds b = playerCollider.bounds;
        Vector2 boxCenter = new Vector2(b.center.x, b.min.y - 0.05f);
        Vector2 boxSize = new Vector2(b.size.x * 0.9f, 0.1f);
        return Physics2D.OverlapBox(boxCenter, boxSize, 0f, layer);
    }

    private void glide()
    {
        if (Keyboard.current.spaceKey.isPressed)
        {
            playerAnimator.SetBool("Floating", true);
            float vy = playerRigidbody.linearVelocityY;
            if (vy < -glideFallSpeed)
            {
                playerRigidbody.linearVelocityY = Mathf.MoveTowards(
                    vy, -glideFallSpeed, glideSmoothing * Time.deltaTime);
            }
        }
        else
        {
            playerAnimator.SetBool("Floating", false);
        }
    }

    // -1 = left wall 1 = right wall, 0 = no wall
    private int GetWallDir()
    {
        Bounds b = playerCollider.bounds;
        Vector2 size = new Vector2(0.1f, b.size.y * 0.8f);
        Vector2 right = new Vector2(b.max.x + 0.05f, b.center.y);
        Vector2 left = new Vector2(b.min.x - 0.05f, b.center.y);

        if (Physics2D.OverlapBox(right, size, 0f, groundLayer)) return 1;
        if (Physics2D.OverlapBox(left, size, 0f, groundLayer)) return -1;
        return 0;
    }

    // Returns true if a wall jump happened this frame
    private bool HandleWall() //returns if wall jump was performed
    {
        int dir = GetWallDir();
        if (dir != 0)
        {
            lastWall = dir;
        }
        float input = 0f;
        if (Keyboard.current.dKey.isPressed) input += 1f;
        if (Keyboard.current.aKey.isPressed) input -= 1f;

        if (dir != 0 && (input == dir || wallGrab) && !IsTouching(groundLayer))
        {
            if (wallGrab == false)
            {
                playerAnimator.SetBool("WallGrab", true);
                wallGrab = true;
            }

            usedDoubleJump = false;   // clinging refreshes your double jump

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                playerRigidbody.linearVelocity = new Vector2(-dir * wallJumpXSpeed, wallJumpYSpeed);
                wallJumpCoyoteTime = wallJumpGracePeriod;

                wallJumpCoyoteTime = 0;
                return true;
            }
            wallJumpCoyoteTime = wallJumpGracePeriod;

            // slide down slowly
            if (playerRigidbody.linearVelocityY < -wallSlideSpeed)
                playerRigidbody.linearVelocityY = -wallSlideSpeed;
            return false;
        }
        else if (wallJumpCoyoteTime > 0)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                playerRigidbody.linearVelocity = new Vector2(-lastWall * wallJumpXSpeed, wallJumpYSpeed);

                return true;
            }
        }
        else if (wallGrab)
        {
            playerAnimator.SetBool("WallGrab", false);
            wallGrab = false;
        }
        return false;
    }


    private bool move(float maxSpeed, float accel, float decel)
    {
        float input = 0f;
        if (Keyboard.current.dKey.isPressed && !Keyboard.current.aKey.isPressed)
        {
            input += 1f;
            if (facingRight == false)
            {
                playerAnimator.SetBool("FacingRight", true);
                facingRight = true;
            }
        }
        else if (Keyboard.current.aKey.isPressed && !Keyboard.current.dKey.isPressed)
        {
            input -= 1f;
            if (facingRight == true)
            {
                playerAnimator.SetBool("FacingRight", false);
                facingRight = false;
            }
        }


        float rate = input == 0f ? decel : accel;
        playerRigidbody.linearVelocityX = Mathf.MoveTowards(
            playerRigidbody.linearVelocityX, input * maxSpeed, rate * Time.deltaTime);
        return input != 0f;
    }

    private void jump()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame
        && ((grounded && birdOnBottom) || (!usedDoubleJump && !birdOnBottom && (canDoubleJump || grounded)) || JumpCoyoteTime > 0)
        && !(playerState == playerStates.BIRDONCATAIRBORN && wallGrab))
        {
            playerRigidbody.linearVelocityY = jumpVelocity;
            if (!grounded && JumpCoyoteTime < 0)
            {
                usedDoubleJump = true;
                playerAnimator.SetTrigger("DoubleJump");
            }
        }
    }
}
