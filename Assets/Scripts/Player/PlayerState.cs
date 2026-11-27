using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;


[RequireComponent(typeof(PlayerController))]
public class PlayerState : MonoBehaviour
{
    [SerializeField] private int health;
    [SerializeField] private int maxHealth;
    [SerializeField] private float stamina;
    [SerializeField] private float maxStamina;
    [SerializeField] private float staminaRecoverAmount;
    [SerializeField] private float blockingRecoveryMultiplier;
    [SerializeField] private float defaultStaminaRecoveryRate;
    private float staminaRecoveryRate;
    private float nextStaminaRecoveryTime;
    private CharacterController characterController;
    private bool isAttacking;
    private bool isBlocking;
    public static PlayerState Instance;
    private PlayerController playerController;
    
    void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }

        CheckDefautValues();

        isAttacking = false;
        isBlocking = false;
        characterController = gameObject.GetComponent<CharacterController>();

        health = maxHealth;
        stamina = maxStamina;
        staminaRecoveryRate = defaultStaminaRecoveryRate;
        nextStaminaRecoveryTime = Time.time;

        playerController = GetComponent<PlayerController>();
    }
    
    void Start()
    {
        
    }

    void Update()
    {
        isAttacking = AnimationEventHandler.Instance.GetIsAttackingPlayer();
        isBlocking = AnimationEventHandler.Instance.GetIsBlockingPlayer();

        // Stamina Gain-Loss logic
        if (playerController.IsAttackingAnimation())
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
            characterController.enabled = false;
            WeaponManager.Instance.GetWeaponAnimator().SetTrigger("Die");

            //ParticleSystem psDeath = Instantiate(deathParticleSystem, this.transform.position, Quaternion.identity);
            //Destroy(psDeath, 1f);

            Invoke(nameof(Die), 3.5f);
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

    public void ReduceStamina(int staminaLoss)
    {
        if(stamina < staminaLoss)
            stamina = 0;
        else
            stamina -= staminaLoss;
    }

    void Die()
    {
        gameObject.SetActive(false);

        //GameManager.Instance.SetState("lose");
        //PlayerPrefs.SetString("result", "YOU DIED!");
    }

    void CheckDefautValues()
    {
        if(maxHealth <= 0)
            maxHealth = 20;

        if(maxStamina <= 0)
            maxStamina = 30;

        if(staminaRecoverAmount <= 0)
            staminaRecoverAmount = 2;

        if(blockingRecoveryMultiplier <= 0)
            blockingRecoveryMultiplier = 0.25f;

        if(defaultStaminaRecoveryRate <= 0)
            defaultStaminaRecoveryRate = 0.4f;
    }

    public int GetHealth() => health;
    public float GetStamina() => stamina;
    public bool HasEnoughStamina(float staminaCost)
    {
        return stamina >= staminaCost;
    }
}