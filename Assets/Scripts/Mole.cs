using UnityEngine;
using System.Collections;

public class Mole : MonoBehaviour
{
    public Animator animator;
    public Rigidbody2D rigidbody;
    public Collider2D arenaCollider;
    public Collider2D moleCollider;
    public LayerMask playerLayer;
    public bool startedBoss = false;
    private float lowerLimit = 1f;
    private float upperLimit = 2f;

    private float health = 100;

    private PlayerStateMachine player;
    public enum moleStates
    {
        DIVE,
        WACKAMOLE,
        POPUP,
        IDLE,
        DEAD,
        SIDESWIPE
    }

    public moleStates moleState = moleStates.IDLE;
    public moleStates wantedMoleState = moleStates.IDLE;

    void FixedUpdate()
    {
        handleStateTransition();
        handleStates();

        if (PlayerInCollider(playerLayer, arenaCollider) != null && !startedBoss)
        {
            startedBoss = true;
            StartCoroutine(StartBoss());
        }

        player = PlayerInCollider(playerLayer, moleCollider);
        if (player != null)
        {
            Debug.Log("HE HIT ME MANAGER YOU NEED TO REMOVE HIM!");
            float direction = player.playerRigidbody.position.x <= rigidbody.position.x ? -1 : 1;
            player.takeHit(2, direction);
        }
    }

    public IEnumerator StartBoss()
    {
        yield return new WaitForSeconds(3f);
        Debug.Log("Mole?");
        setState(moleStates.POPUP);
    }

    public void handleStateTransition()
    {
        if (moleState == wantedMoleState) return;
        if (health <= 0) wantedMoleState = moleStates.DEAD;

        moleState = wantedMoleState;

        switch (moleState)
        {
            case moleStates.IDLE:
                StartCoroutine(moveUnderTheGround());
                break;
            case moleStates.POPUP:
                animator.SetTrigger("POPUP");
                break;
            case moleStates.WACKAMOLE:
                animator.SetTrigger("WACKAMOLE");
                break;
            case moleStates.DIVE:
                animator.SetTrigger("DIVE");
                break;
            case moleStates.DEAD:
                break;
        }
    }

    public void handleStates()
    { 
        switch (moleState)
        {
            case moleStates.IDLE:
                break;
            case moleStates.POPUP:
                break;
            case moleStates.WACKAMOLE:
                break;
            case moleStates.DIVE:
                break;
        }
    }

    public void setState(moleStates newState) 
    {
        wantedMoleState = newState;
    }

    public IEnumerator moveUnderTheGround()
    {
        PlayerStateMachine targetPlayer = PlayerInCollider(playerLayer, arenaCollider);
        if(targetPlayer!=null){
            float randomX = targetPlayer.playerRigidbody.position.x + Random.Range(-2f, 2f);
            Bounds arenaBounds = arenaCollider.bounds;
            randomX = Mathf.Clamp(randomX, arenaBounds.min.x + 1f, arenaBounds.max.x - 1f);

            rigidbody.position = new Vector2(randomX, rigidbody.position.y);
        }

        yield return new WaitForSeconds(Random.Range(lowerLimit, upperLimit));
        setState(moleStates.WACKAMOLE);
    }

    public void OnAnimationEnd(moleStates finishedState)
    {
        switch (finishedState)
        {
            case moleStates.POPUP:
                Debug.Log("PopUp finished!");
                StartCoroutine(delayedDive());
                break;

            case moleStates.DIVE:
                setState(moleStates.IDLE);
                break;

            case moleStates.WACKAMOLE:
                setState(moleStates.IDLE);
                break;
        }
    }

    public IEnumerator delayedDive()
    {
        yield return new WaitForSeconds(0.75f);
        setState(moleStates.DIVE);
    }

    private PlayerStateMachine PlayerInCollider(LayerMask layer, Collider2D collider)
    {
        Bounds b = collider.bounds;
        Collider2D hit = Physics2D.OverlapBox(b.center, b.size, 0f, layer);
        
        if (hit != null)
        {
            return hit.GetComponentInParent<PlayerStateMachine>();
        }
        
        return null;
    }
}
