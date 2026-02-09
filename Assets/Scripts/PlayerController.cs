using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem; // New Input System 네임스페이스 추가

public class PlayerController : MonoBehaviour
{
    Camera mainCam;
    NavMeshAgent agent;
    Animator animator; // 애니메이터 컴포넌트 추가

    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Abilities")]
    public GameObject fireballPrefab;
    public Transform firePoint; // 파이어볼이 발사될 위치 (손 등)
    public float blinkDistance = 100f;

    [Header("Cooldowns")]
    public float fireballCooldown = 1f;
    public float fireballTimer = 0f;
    public float teleportCooldown = 5f;
    public float teleportTimer = 0f;

    void Start()
    {
        currentHealth = maxHealth; // 체력 초기화
        mainCam = Camera.main;
        agent = GetComponent<NavMeshAgent>();
        // 모델이 자식 오브젝트에 있는 경우가 많으므로 GetComponentInChildren 사용
        animator = GetComponentInChildren<Animator>(); 
        
        if (animator != null)
        {
            animator.applyRootMotion = false;
        }
    }

    void Update()
    {
        UpdateCooldowns();
        HandleInput();
        UpdateAnimations();
    }

    void UpdateCooldowns()
    {
        if (fireballTimer > 0) fireballTimer -= Time.deltaTime;
        if (teleportTimer > 0) teleportTimer -= Time.deltaTime;
    }

    void HandleInput()
    {
        // 1. 마우스 우클릭: 이동
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();
            ProcessMoveInput(mousePos);
        }

        // 2. Q키: 파이어볼
        if (Keyboard.current.qKey.wasPressedThisFrame && fireballTimer <= 0)
        {
            UseFireball();
        }

        // 3. F키: 점멸 (Teleport)
        if (Keyboard.current.fKey.wasPressedThisFrame && teleportTimer <= 0)
        {
            UseTeleport();
        }

        // 4. G키: 춤
        if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            // 춤출 때는 이동을 멈춥니다.
            if (agent != null) agent.ResetPath();
            if (animator != null) animator.SetTrigger("Dance_G");
        }
    }

    public void ExternalMoveInput(Vector2 screenPos)
    {
        // 외부 입력 (Python 등)에서 호출
        ProcessMoveInput(screenPos);
    }

    void ProcessMoveInput(Vector2 screenPos)
    {
        if (mainCam != null)
        {
            Ray ray = mainCam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f))
            {
                agent.SetDestination(hit.point);
                
                // 이동 시 춤 트리거 초기화 (이동하면 춤이 중단되도록)
                if (animator != null) animator.ResetTrigger("Dance_G");
            }
        }
    }

    void UseFireball()
    {
        fireballTimer = fireballCooldown;
        if (animator != null) animator.SetTrigger("Fireball_Q");

        // 마우스 방향으로 발사
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = mainCam.ScreenPointToRay(mousePos);
        if (Physics.Raycast(ray, out RaycastHit hit, 1000f))
        {
            Vector3 targetDir = (hit.point - transform.position).normalized;
            targetDir.y = 0; // 높이 보정
            
            // 캐릭터가 발사 방향을 바라보게 함
            transform.forward = targetDir;

            if (fireballPrefab != null)
            {
                Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + Vector3.up;
                GameObject fireball = Instantiate(fireballPrefab, spawnPos, Quaternion.LookRotation(targetDir));
                
                // 본인과 충돌하지 않도록 태그 설정
                Projectile proj = fireball.GetComponent<Projectile>();
                if (proj != null) proj.senderTag = "Player";
            }
        }
    }

    void UseTeleport()
    {
        teleportTimer = teleportCooldown;
        if (animator != null) animator.SetTrigger("Teleport_F");

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = mainCam.ScreenPointToRay(mousePos);
        
        if (Physics.Raycast(ray, out RaycastHit hit, 1000f))
        {
            Vector3 targetPos = hit.point;
            Vector3 diff = targetPos - transform.position;

            // 최대 거리 제한 (100)
            if (diff.magnitude > blinkDistance)
            {
                targetPos = transform.position + (diff.normalized * blinkDistance);
            }

            // NavMeshAgent.Warp는 에이전트를 순간이동시킬 때 필수입니다.
            agent.Warp(targetPos);
        }
    }

    void UpdateAnimations()
    {
        if (animator != null && agent != null)
        {
            float currentSpeed = agent.velocity.magnitude;
            animator.SetFloat("Speed", currentSpeed);
        }
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log("Player has died!");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver(false); // Player Lost
        }
    }
}
