using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour
{
    private static readonly int IsBlockingHash = Animator.StringToHash("isBlocking");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    [SerializeField] public Transform[] waypoints;
    [SerializeField] private GameObject player;

    [Header("Speed Settings")]
    [SerializeField] private float patrolSpeed;
    [SerializeField] private float chaseSpeed;
    [SerializeField] private float fleeSpeed;

    [Header("Combat")]
    [SerializeField] private float meleeRange;
    [SerializeField] private float attackSpeed;
    [SerializeField] private float attackCooldown;
    [SerializeField] private float attackRotationSpeed = 360f;
    [SerializeField] private float hitTurnSpeed = 360f;
    [Header("Attack Lunge")]
    [SerializeField] private float lungeTriggerDistance = 2.5f;
    [SerializeField] private float lungeMaxDistance = 7f;       
    [SerializeField] private float lungeSpeed = 12f;
    [SerializeField] private float lungeStopDistance = 1.5f;    // keep this <= meleeRange
    [SerializeField] private float lungeMaxTime = 0.5f;
    [SerializeField] private float lungeAlignAngle = 10f;       // must be facing the player within this angle to launch

    private bool windUpOver = false;
    private bool hasLunged = false;
    private bool isLunging = false;
    private float lungeEndTime;

    private bool isTurningToHitter = false;
    public bool isTurningToAttack = false;
    public AIState currentState;
    private EnemyState enemyState;
    private NavMeshAgent agent;
    //private CharacterController characterController;
    private PlayerState playerState;
    private Animator animator;
    private int destPoint = 0;
    private float nextAttackTime;
    private float distance;
    private bool leftPatrol = false;
    private bool isAttacking = false;
    private bool isBlocking = false;
    private CharacterController characterController;
    void Awake()
    {
        agent = gameObject.GetComponent<NavMeshAgent>();
        playerState = player.GetComponent<PlayerState>();
        characterController = gameObject.GetComponent<CharacterController>();

        if (lungeStopDistance > meleeRange)
        {
            lungeStopDistance = meleeRange;
        }

        if (lungeTriggerDistance < meleeRange)
        {
            lungeTriggerDistance = meleeRange + 2.5f;
        }
    }

    void Start()
    {
        enemyState = gameObject.GetComponent<EnemyState>();
        animator = gameObject.GetComponentInChildren<Animator>();
        SetNextWaypoint();
    }

    // Update is called once per frame
    void Update()
    {   
        // Pending attack
        if (isTurningToAttack)
        {
            RotateBeforeAttack();
            return;
        }

        // While attacking, handle wind-up tracking and lunge, then skip everything else
        if (isAttacking)
        {
            UpdateAttack();
            return;
        }

        currentState = enemyState.GetState();
        
        // If enemy dead, trigger death logic
        if(currentState == AIState.Dead)
        {
            animator.SetFloat(SpeedHash, 0);
            animator.SetTrigger(DieHash);
            return;
        }

        if (isTurningToHitter)
        {
        // If detection kicked in (Chase/Flee), stop turning and let that state take over
        if (currentState != AIState.Patrol)
        {
            StopTurningToHitter();
        }
        else
        {
            TurnToHitter();
            return;
        }
}

        // If player is dead, no reason to keep walking
        if (playerState.GetHealth() <= 0)
        {
            animator.SetFloat(SpeedHash, 0);
            return;
        }
        

        switch (currentState)
        {
            case AIState.Patrol:
                agent.speed = patrolSpeed;
                animator.SetFloat(SpeedHash, agent.speed);
                Patrol();
                break;
            case AIState.Chase:
                agent.speed = chaseSpeed;
                Chase();
                break;
            case AIState.Flee:
                agent.speed = fleeSpeed;
                animator.SetFloat(SpeedHash, agent.speed);
                Flee();
                break;
        }
    }
    void Patrol()
    {
        // Recalculate where the nearest patrol point is
        if (leftPatrol)
        {
            agent.ResetPath();
            SetNextWaypoint();
        }

        // Keep patrolling with the intended route
        else if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            SetNextWaypoint();
        }
    }
    
    void Chase()
    {
        distance = enemyState.GetDistance();

        leftPatrol = true;
        
        // Can't interact with player yet, keep chasing
        if (distance > meleeRange)
        {
            // In case enemy hasn't stopped blocking while player is away
            if (isBlocking)
            {
                Unblock();
            }

            isTurningToAttack = false;

            agent.updateRotation = true;
            agent.isStopped = false;
            agent.speed = chaseSpeed;

            animator.SetFloat(SpeedHash, chaseSpeed, 0.1f, Time.deltaTime);
            agent.SetDestination(player.transform.position);
        }

        // Can either Attack, Block or Unblock
        else  
        {
            // Conditions to block/unblock
            // If player is in range and is attacking, block
            if (!IsAttackingAnimation()
                && player.GetComponent<PlayerController>().IsAttackingAnimation()
                && !isAttacking //maybe remove?
                && enemyState.HasEnoughStamina(1))
            {
                Block();
            }

            // If player isn't attacking, no reason to keep blocking
            else if(isBlocking 
               && !player.GetComponent<PlayerController>().IsAttackingAnimation())
            {
                Unblock();
            }

            // Interested in Attacking
            else if(!isBlocking)
            {
                animator.SetFloat(SpeedHash, 0f, 0.1f, Time.deltaTime);

                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
                agent.updateRotation = false;

                isTurningToAttack = true;
            }
        }
        
    }

    void Flee()
    {
        leftPatrol = true;

        if (isBlocking)
        {
            Unblock();
        }

        isTurningToAttack = false;
        agent.isStopped = false;
        agent.updateRotation = true;

        // Run in the opposite direction of which the player is approaching from
        Vector3 fleeDir = transform.position - player.transform.position;
        Vector3 destination = transform.position + fleeDir.normalized * 10;
        agent.SetDestination(destination);
    }
    
    private void RotateBeforeAttack()
    {
        // Finish attack logic early if player is no longer in range
        if(enemyState.GetDistance() > meleeRange)
        {
            isTurningToAttack = false;
            FinishAttack();
            return;
        }
        // Not enough stamina to attack: stop turning so the state machine can switch to Flee
        if (!enemyState.HasEnoughStamina(enemyState.GetAttackCost()))
        {
            isTurningToAttack = false;
            agent.updateRotation = true;
            agent.isStopped = false;
            return;
        }

        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0f;

        // Rotation needed negligible
        if (direction.sqrMagnitude < 0.001f)
            return;

        // Get rotation needed to face player
        Quaternion targetRotation = Quaternion.LookRotation(direction);

        // Apply rotation smoothly over time
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            attackRotationSpeed * Time.deltaTime
        );

        // Check whether the enemy is facing the player and has stamina to attack
        if (Quaternion.Angle(transform.rotation, targetRotation) < 1f 
            && enemyState.HasEnoughStamina(enemyState.GetAttackCost()))
        {
            isTurningToAttack = false;
            Attack();
        }
    }

    public void Attack()
    {

        if (isAttacking || distance > meleeRange)
            return;

        enemyState.ReduceStamina(enemyState.GetAttackCost());

        isAttacking = true;
        windUpOver = false;
        hasLunged = false;
        isLunging = false;
        nextAttackTime = Time.time + attackCooldown;

        agent.isStopped = true;
        agent.ResetPath();

        characterController.enabled = false;

        animator.SetFloat(SpeedHash, 0f);
        animator.SetFloat(AttackSpeedHash, attackSpeed);
        animator.SetTrigger(AttackHash);

        Invoke(nameof(FinishAttack), attackCooldown);
    }
    
    private void FinishAttack()
    {
        isAttacking = false;
        isLunging = false;
        characterController.enabled = true;

        agent.updateRotation = true;
        agent.isStopped = false;
    }
    
    private void UpdateAttack()
    {
        // Stop adjusting once attack frames start
        if (!windUpOver && enemyState.AreAttackFramesActive())
            windUpOver = true;

        // Animation ended early, so cancel any lunge
        if (isLunging && windUpOver && !IsAttackingAnimation())
            isLunging = false;

        Vector3 toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        if (dist < 0.001f)
            return;

        // Rotate toward the player until the attack frames begin
        if (!windUpOver)
        {
            // Calculate rotation
            Quaternion targetRotation = Quaternion.LookRotation(toPlayer);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                attackRotationSpeed * Time.deltaTime
            );

            // Launch when he faces the player and player within range to get launched at
            if (!hasLunged
                && dist > lungeTriggerDistance
                && dist <= lungeMaxDistance
                && Vector3.Angle(transform.forward, toPlayer) <= lungeAlignAngle)
            {
                hasLunged = true;
                isLunging = true;
                lungeEndTime = Time.time + lungeMaxTime;
            }
        }

        // Lunge movement
        if (isLunging)
        {
            // If reached target or finished allowed launch time 
            if (dist <= lungeStopDistance || Time.time >= lungeEndTime)
            {
                isLunging = false;
            }
            else
            // keep moving
            {
                float step = Mathf.Min(lungeSpeed * Time.deltaTime, dist - lungeStopDistance);
                agent.Move(toPlayer.normalized * step);
            }
        }
    }

    public bool IsAttackingAnimation()
    {

        // if currently changing states, gameobject can either still be exiting or entering attack animation
        if (animator.IsInTransition(0))
        {
            return animator.GetCurrentAnimatorStateInfo(0).IsName("Attack")
                || animator.GetNextAnimatorStateInfo(0).IsName("Attack");
        }

        // otherwise directly check if gameobject is already attacking
        return animator.GetCurrentAnimatorStateInfo(0).IsName("Attack");
    }

    public void Block()
    {
        if (isBlocking)
            return;

        isBlocking = true;

        agent.isStopped = true;
        agent.ResetPath();
        agent.velocity = Vector3.zero;

        animator.SetFloat(SpeedHash, 0f);

        animator.SetBool(IsBlockingHash, true);
    }

    public void Unblock()
    {
        if (!isBlocking)
            return;

        isBlocking = false;

        animator.SetBool(IsBlockingHash, false);

        agent.isStopped = false;
        agent.updateRotation = true;
    }

    void Die()
    {
        gameObject.SetActive(false);
    }

    void SetNextWaypoint()
    {
        if (waypoints.Length == 0) return;

        // If the enemy has chased the player before entering this method, re-route to nearest waypoint 
        if (leftPatrol)
        {
            agent.SetDestination(FindNearestWaypoint().position);
            leftPatrol = false;
        }
        // Otherwise just go to next expected waypoint
        else
        {
            agent.SetDestination(waypoints[destPoint].position);
        }

        destPoint = (destPoint + 1) % waypoints.Length;   
    }

    private Transform FindNearestWaypoint()
    {
        float minDist = Mathf.Infinity;
        int minWPIndx = 0;
        for (int i = 0; i < waypoints.Length; i++)
        {
            float currentDistance = Vector3.Distance(transform.position, waypoints[i].position);
            if (currentDistance < minDist)
            {
                minWPIndx = i;
                minDist = currentDistance;
            }
        }
        destPoint = minWPIndx % waypoints.Length;
        return waypoints[minWPIndx];
    }

    // Called by EnemyState when the enemy takes damage
    public void TurnTowardsPlayer()
    {
        if (isAttacking || isTurningToHitter)
            return;

        isTurningToHitter = true;

        // Stop walking and take over rotation from the agent
        agent.isStopped = true;
        agent.updateRotation = false;
        animator.SetFloat(SpeedHash, 0f);
    }

    private void TurnToHitter()
    {
        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            StopTurningToHitter();
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            hitTurnSpeed * Time.deltaTime
        );

        // Finished facing the player
        if (Quaternion.Angle(transform.rotation, targetRotation) < 1f)
        {
            StopTurningToHitter();
        }
    }

    private void StopTurningToHitter()
    {
        isTurningToHitter = false;
        agent.updateRotation = true;
        agent.isStopped = false;
    }

}
