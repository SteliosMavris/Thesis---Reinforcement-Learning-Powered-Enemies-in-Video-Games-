using Unity.VisualScripting;
using UnityEngine;

public class AttackDetection : MonoBehaviour
{
    public bool appliedDamage;
    public bool damageBlocked;
    void Awake()
    {
        appliedDamage = false;
        damageBlocked = false;
    }

    void Start()
    {
        
    }

    
    private void OnTriggerStay(Collider other)
    {
        string targetTag = "";
        bool isAttacking = false;

        // Identify attacker
        if (GetComponentInParent<PlayerState>() != null)
        {
            targetTag = "Enemy";
            isAttacking = AnimationEventHandler.Instance.GetIsAttackingPlayer();
        }
        else if (GetComponentInParent<EnemyState>() != null)
        {
            targetTag = "Player";
            isAttacking = AnimationEventHandler.Instance.GetIsAttackingEnemy();
        }

        // No reason to detect attacks if either hitboxes not active, attack was blocked or damage already was applied
        if (!isAttacking || damageBlocked || appliedDamage)
            return;

        // Check shieldbox
        if (other.CompareTag("Shieldbox"))
        {
            bool isBlocking = false;
            PlayerState player = null;
            EnemyState enemy = null;
            
            if (other.GetComponentInParent<PlayerState>() != null)
            {
                isBlocking = AnimationEventHandler.Instance.GetIsBlockingPlayer();
                player = other.GetComponentInParent<PlayerState>();
                enemy = GetComponentInParent<EnemyState>();                
            }

            else if (other.GetComponentInParent<EnemyState>() != null)
            {
                isBlocking = AnimationEventHandler.Instance.GetIsBlockingEnemy();
                player = GetComponentInParent<PlayerState>();
                enemy = other.GetComponentInParent<EnemyState>();

                Debug.Log("Enemy shield detected");
                Debug.Log("Enemy blocking: " + isBlocking);
                Debug.Log("Enemy reference: " + enemy);
            }

            // Check if attack collided while other gameobject's shieldbox was active
            if (isBlocking)
            {
                if(other.GetComponentInParent<PlayerState>() != null)
                {
                    player.ReduceStamina(enemy.GetStrength());
                }
                else if(other.GetComponentInParent<EnemyState>() != null)
                {
                    Debug.Log("Enemy lost stamina from blocking!");
                    Debug.Log("Weapon damage: " + WeaponManager.Instance.GetWeaponDamage());
                    Debug.Log("Stamina before: " + enemy.GetStamina());
                    enemy.ReduceStamina(WeaponManager.Instance.GetWeaponDamage());
                    Debug.Log("Stamina after: " + enemy.GetStamina());
                }
                damageBlocked = true;
            }

            // Will keep returning until attack collides with target's hurtbox
            return;
        }

        // Check hurtbox
        if (other.CompareTag(targetTag) && other is CapsuleCollider)
        {
            if (targetTag == "Enemy")
            {
                EnemyState enemy = other.GetComponentInParent<EnemyState>();

                if (enemy != null)
                {
                    enemy.ReduceHealth(WeaponManager.Instance.GetWeaponDamage());
                }
            }
            else if (targetTag == "Player")
            {
                PlayerState player = other.GetComponentInParent<PlayerState>();
                EnemyState enemy = GetComponentInParent<EnemyState>();

                if (player != null && enemy != null)
                {
                    player.ReduceHealth(enemy.GetStrength());
                }
            }

            // Remember that health was deducted so same attack won't damage same target twice
            appliedDamage = true;
        }
    }

    // When attack animation finishes, this method is called to reset flags that prevent additional damage
    public static void ResetAttack(AttackDetection thisGameobject)
    {
        thisGameobject.appliedDamage = false;
        thisGameobject.damageBlocked = false;
    }

}