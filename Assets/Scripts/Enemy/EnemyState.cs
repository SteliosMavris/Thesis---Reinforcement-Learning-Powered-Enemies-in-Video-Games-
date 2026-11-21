using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(EnemyController))]
public class EnemyState : MonoBehaviour
{
    [SerializeField] private int health;
    [SerializeField] private int maxHealth;
    [SerializeField] private int stamina;
    [SerializeField] private int maxStamina;
    [SerializeField] private int staminaRecoverAmount;
    [SerializeField] private float blockingRecoveryMultiplier;
    [SerializeField] private float defaultStaminaRecoveryRate;
    [SerializeField] private int attackCost;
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
        else if (distance > detectionRange)
        {
            currentState = AIState.Patrol;
        }
        else if (currentState == AIState.Chase)
        {
            // Keep chasing while the player remains within detection range
            currentState = AIState.Chase;
        }
        else if (playerAngle < fieldOfView / 2)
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

        // When enemy gets hit, draw enemy's attention by turning towards the player
        if(currentState == AIState.Patrol)
        {
            Vector3 direction = player.transform.position - transform.position;
            direction.y = 0f;

            // Rotation needed negligible
            //if (direction.sqrMagnitude < 0.001f)
            //    return;

            // Get rotation needed to face player
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            // Apply rotation smoothly over time
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 360f * Time.deltaTime);
        }
    }

    private void RecoverStamina(int staminaGain)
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

    public void ReduceStamina(int staminaLoss)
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
            maxHealth = 20;

        if(maxStamina <= 0)
            maxStamina = 35;

        if(staminaRecoverAmount <= 0)
            staminaRecoverAmount = 2;

        if(blockingRecoveryMultiplier <= 0)
            blockingRecoveryMultiplier = 0.25f;

        if(defaultStaminaRecoveryRate <= 0)
            defaultStaminaRecoveryRate = 0.5f;
    
        if(attackCost <= 0)
            attackCost = 5;
    }

    public int GetHealth() => health;
    public int GetStamina() => stamina;
    public int GetStrength() => strength;
    public float GetDistance() => distance;
    public int GetAttackCost() => attackCost;
    public bool HasEnoughStamina(int staminaCost)
    {
        return stamina >= staminaCost;
    }
    public AIState GetState() => currentState;
}