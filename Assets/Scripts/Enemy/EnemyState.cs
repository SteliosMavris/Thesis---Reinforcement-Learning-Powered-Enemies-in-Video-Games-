using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(EnemyController))]
public class EnemyState : MonoBehaviour
{
    [SerializeField] private int health;
    [SerializeField] private int maxHealth;
    [SerializeField] private float stamina;
    [SerializeField] private float maxStamina;
    [SerializeField] private float staminaRecoverAmount;
    [SerializeField] private float blockingRecoveryMultiplier;
    [SerializeField] private float defaultStaminaRecoveryRate;
    [SerializeField] private float attackCost;
    private float staminaRecoveryRate;
    private float nextStaminaRecoveryTime;
    [SerializeField] private int strength;

    [SerializeField] private PlayerState player;
    [SerializeField] private Animator animator;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 15f;
    [SerializeField] private float fieldOfView = 60f;
    private float playerAngle;
    private float distance;
    private bool isAttacking;
    private bool isBlocking;
    private bool alerted = false;
    public AIState currentState = AIState.Patrol;
    private EnemyController enemyController;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        distance = 0;

        CheckDefautValues();

        health = maxHealth;
        stamina = maxStamina;
        staminaRecoveryRate = defaultStaminaRecoveryRate;
        nextStaminaRecoveryTime = Time.time;

        enemyController = GetComponent<EnemyController>();
    }

    void Start()
    {
        
    }

    void Update()
    {
        isAttacking = AnimationEventHandler.Instance.GetIsAttackingEnemy();
        isBlocking = AnimationEventHandler.Instance.GetIsBlockingEnemy();

        distance = Vector3.Distance(transform.position, player.transform.position);

        Vector3 dirToPlayer = (player.transform.position - transform.position).normalized;

        playerAngle = Vector3.Angle(transform.forward, dirToPlayer);

        // Lose alert only if the player gets out of range
        if (distance > detectionRange * 2f)
        {
            alerted = false;
        }

        if (health <= 0)
        {
            currentState = AIState.Dead;
        }
        else if (currentState == AIState.Chase && health < 2)
        {
            currentState = AIState.Flee;
        }
        else if (currentState == AIState.Chase && !HasEnoughStamina(GetAttackCost()))
        {
            currentState = AIState.Flee;
        }
        else if (currentState == AIState.Flee)
        {
            // Keep fleeing until sufficient amount of stamina is back up (and health isn't critically low)
            if (!HasEnoughStamina(GetAttackCost() * 3) || health < 2)
            {
                currentState = AIState.Flee;
            }
            else
            {
                // Recovered: resume the fight if the player is still nearby, otherwise patrol
                currentState = distance <= detectionRange ? AIState.Chase : AIState.Patrol;
            }
        }
        else if (distance > detectionRange)
        {
            currentState = AIState.Patrol;
        }
        else if (distance > detectionRange && !alerted)
        {
            currentState = AIState.Patrol;
        }
        else if (currentState == AIState.Chase)
        {
            // Keep chasing while the player remains within detection range
            currentState = AIState.Chase;
        }
        else if (playerAngle < fieldOfView / 2 || alerted)
        {
            // Only use field of view when initially detecting the player
            currentState = AIState.Chase;
        }
        else
        {
            currentState = AIState.Patrol;
        }

        // Stamina Gain-Loss logic
        if (enemyController.IsAttackingAnimation())
        {
            staminaRecoveryRate = 0;
        }
        else if (isBlocking)
        {
            staminaRecoveryRate = defaultStaminaRecoveryRate * blockingRecoveryMultiplier;
        }
        else
        {
            staminaRecoveryRate = defaultStaminaRecoveryRate;
        }

        if(stamina < maxStamina
            && Time.time > nextStaminaRecoveryTime
            && !isAttacking
            && staminaRecoveryRate > 0)
        {
            RecoverStamina(staminaRecoverAmount);
        }

    }

    public void Heal(int healAmount)
    {
        if(health + healAmount > maxHealth)
        {
            health = maxHealth;
        }
        else
        {
            health += healAmount;
        }
    }

    public void ReduceHealth(int damage)
    {
        health-=damage;

        if (health <= 0)
        {
            currentState = AIState.Dead;
            Invoke(nameof(Die), 3.5f);
        }

        // When enemy gets hit while patrolling, alert him
        if (currentState == AIState.Patrol && health > 0)
        {
            alerted = true;
            currentState = AIState.Chase;
        }
    }

    private void RecoverStamina(float staminaGain)
    {
        if(stamina + staminaGain > maxStamina)
        {
            stamina = maxStamina;
        }
        else
        {
            stamina += staminaGain;
        }

        nextStaminaRecoveryTime = Time.time + 1/staminaRecoveryRate;
    }

    public void ReduceStamina(float staminaLoss)
    {
        if(stamina < staminaLoss)
            stamina = 0;
        else
            stamina -= staminaLoss;
    }

    private void Die()
    {
        Destroy(gameObject);
    }

    void CheckDefautValues()
    {
        if(maxHealth <= 0)
            maxHealth = 30;

        if(maxStamina <= 0)
            maxStamina = 25;

        if(staminaRecoverAmount <= 0)
            staminaRecoverAmount = 1.5f;

        if(blockingRecoveryMultiplier <= 0)
            blockingRecoveryMultiplier = 0.25f;

        if(defaultStaminaRecoveryRate <= 0)
            defaultStaminaRecoveryRate = 1f;
    
        if(attackCost <= 0)
            attackCost = 5f;
    }

    public int GetHealth() => health;
    public float GetStamina() => stamina;
    public int GetStrength() => strength;
    public float GetDistance() => distance;
    public float GetAttackCost() => attackCost;
    public bool AreAttackFramesActive() => isAttacking;
    public bool HasEnoughStamina(float staminaCost)
    {
        if (staminaCost > maxStamina)
        {
            staminaCost = maxStamina;
        }

        return stamina >= staminaCost;
    }
    public AIState GetState() => currentState;
}