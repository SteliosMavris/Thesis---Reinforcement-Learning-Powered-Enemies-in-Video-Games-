using System.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerController : MonoBehaviour
{
    private static readonly int isBlockingHash = Animator.StringToHash("isBlocking");
    private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    //[SerializeField] private GameObject enemy;

    [Header("Movement")]
    [SerializeField] private float speed = 5.0f;
    [SerializeField] private Transform cameraTransform;

    private WeaponManager weaponManager;
    private bool canSwapWeapons;

    /*
    [Header("Particle Systems")]
    [SerializeField] ParticleSystem hitParticleSystem;
    [SerializeField] ParticleSystem deathParticleSystem;
    */

    private bool isAttacking;
    private bool isBlocking;
    private WeaponType weaponType;
    private float nextAttackTime;
    private Vector3 direction;
    private Vector3 downwardSpeed;
    //private EnemyAI enemyAI;
    private Animator animator;
    private CharacterController characterController;
    public static PlayerController Instance;
    void Awake()
    {   
        //enemyAI = enemy.GetComponent<EnemyAI>();

        if(Instance == null)
        {
            Instance = this;
        }

        characterController = gameObject.GetComponent<CharacterController>();
        weaponManager = gameObject.GetComponent<WeaponManager>();
        cameraTransform = Camera.main.transform;
        canSwapWeapons = true;
    }

    void Start()
    {
        animator = weaponManager.GetWeaponAnimator();        
    }

    // Update is called once per frame
    void Update()
    {
        animator = weaponManager.GetWeaponAnimator();        

        if (PlayerState.Instance.GetHealth() <= 0)
            return;
        
        float input_x = Input.GetAxis("Horizontal");
        float input_z = Input.GetAxis("Vertical");
        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up);
        direction = (forward * input_z + right * input_x).normalized;

        if(characterController.enabled == true)
        {
            if (direction == Vector3.zero)
                animator.SetFloat(SpeedHash, 0f);
            else
                animator.SetFloat(SpeedHash, speed);

            characterController.Move(speed * Time.deltaTime * direction);
        
            if (characterController.isGrounded && downwardSpeed.y < 0)
                downwardSpeed.y = 0f;

            downwardSpeed.y -= 9.81f * Time.deltaTime;
            characterController.Move(downwardSpeed * Time.deltaTime); 
            
            if (direction != Vector3.zero)
                transform.forward = direction;
        }

        isAttacking = AnimationEventHandler.Instance.GetIsAttackingPlayer();
        isBlocking = AnimationEventHandler.Instance.GetIsBlockingPlayer();
        weaponType = WeaponManager.Instance.GetWeaponType();
        
        if(Mouse.current == null)
            return;

        // Conditions to attack
        if (!isAttacking 
            && characterController.enabled == true
            && Mouse.current.leftButton.wasPressedThisFrame
            && !isBlocking
            && PlayerState.Instance.HasEnoughStamina(
                WeaponManager.Instance.GetWeaponStaminaCost()))
        {
            Attack();
            return;
        }
        
        // Conditions to block/unblock
        if (!IsAttackingAnimation()
            && !isAttacking //maybe remove?
            && Mouse.current != null
            && weaponType == WeaponType.Sword)
        {
            if ((!Mouse.current.rightButton.isPressed || !PlayerState.Instance.HasEnoughStamina(1)) 
                && isBlocking)
            {
                Unblock();
            }
            else if (Mouse.current.rightButton.isPressed && PlayerState.Instance.HasEnoughStamina(1))
            {
                Block();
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

    public void Attack()
    {
        if (isAttacking)
            return;
        
        characterController.enabled = false;

        // Stamina cost for attacking
        PlayerState.Instance.ReduceStamina(WeaponManager.Instance.GetWeaponStaminaCost());

        isAttacking = true;
        isBlocking = false;
        canSwapWeapons = false;
        
        if(WeaponManager.Instance.GetWeaponType() == WeaponType.Sword)
            animator.SetBool(isBlockingHash, false);

        animator.SetFloat(SpeedHash, 0f);

        animator.SetFloat(AttackSpeedHash, WeaponManager.Instance.GetWeaponAttackSpeed());

        animator.ResetTrigger(AttackHash);
        animator.SetTrigger(AttackHash);
    }

    public void Block()
    {
        characterController.enabled = false;
        
        isBlocking = true;
        canSwapWeapons = false;
        
        animator.SetBool(isBlockingHash, true);

        animator.SetFloat(SpeedHash, 0f);        
    }

    public void Unblock()
    {
        isBlocking = false;
        canSwapWeapons = true;

        animator.SetBool(isBlockingHash, false);

        characterController.enabled = true;
    }

    public bool GetCanSwapWeapons() => canSwapWeapons;
    public void SetCanSwapWeapons(bool value)
    {
        canSwapWeapons = value;
    }
}