using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class EnemyController : MonoBehaviour
{
    [Header("References")]
    public Transform target; // Player
    public GameObject fireballPrefab;
    public Transform firePoint;
    public Image healthBarFill; // World Space Canvas의 Image

    [Header("Stats")]
    public float maxHealth = 100f;
    public float currentHealth;
    public float moveSpeed = 4f; // 약간 상향
    private float visualHealthFill; // Smoothing용

    [Header("AI Settings")]
    public float attackRange = 50f; // 사거리 대폭 상향
    public float minKiteDistance = 20f; // 20m 이내면 도망
    public float maxKiteDistance = 45f; // 45m 이내면 사격 (50m 사거리 활용)
    
    [Header("Cooldowns")]
    public float fireballCooldown = 1f; // 스팸을 위해 쿨타임 대폭 감소
    private float fireballTimer = 0f;
    private float nextFireballDelay = 0f; // 랜덤 딜레이용
    
    public float teleportCooldown = 5f;
    private float teleportTimer = 0f;

    [Header("Movement Logic")]
    private float strafeTimer = 0f;
    private int strafeDirection = 1;

    private NavMeshAgent agent;
    private Animator animator;

    void Start()
    {
        currentHealth = maxHealth;
        visualHealthFill = 1f;
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = 0; // Kiting 로직에서 직접 제어하므로 0으로 설정
        }
    }

    void Update()
    {
        if (target == null) return;

        UpdateCooldowns();
        BehaviorLogic();
        UpdateUI();
    }

    void UpdateCooldowns()
    {
        if (fireballTimer > 0) fireballTimer -= Time.deltaTime;
        if (teleportTimer > 0) teleportTimer -= Time.deltaTime;
        
        // 공격 준비 게이지는 거리와 상관없이 줄어들도록 변경 (더 공격적으로)
        if (fireballTimer <= 0 && nextFireballDelay > 0) 
        {
            nextFireballDelay -= Time.deltaTime;
        }
    }

    void BehaviorLogic()
    {
        float distance = Vector3.Distance(transform.position, target.position);

        // 1. 체력이 낮으면 도망 (30% 이하, Teleport 사용 가능 시)
        if (currentHealth < maxHealth * 0.3f && teleportTimer <= 0)
        {
            UseTeleport();
            return;
        }

        // 2. 공격 로직
        if (distance <= attackRange)
        {
            FaceTarget();
            
            // 쿨타임이 다 됐고, 랜덤 딜레이도 끝났으면 발사
            if (fireballTimer <= 0 && nextFireballDelay <= 0)
            {
                UseFireball();
                // 다음 사격을 위한 랜덤 딜레이 설정 (0.5초 ~ 1.5초로 약간 단축)
                nextFireballDelay = Random.Range(0.5f, 1.5f);
            }
        }

        // 3. 스마트 이동 (Kiting & Strafe)
        if (agent != null)
        {
            Vector3 targetDestination = transform.position;

            if (distance < minKiteDistance)
            {
                // 너무 가까움: 반대 방향으로 도망 (Backpedal)
                Vector3 dirToPlayer = (transform.position - target.position).normalized;
                targetDestination = transform.position + dirToPlayer * 5f;
            }
            else if (distance > maxKiteDistance)
            {
                // 너무 멂: 플레이어 쪽으로 이동
                targetDestination = target.position;
            }
            else
            {
                Vector3 sideDir = Vector3.Cross(target.position - transform.position, Vector3.up).normalized;
                Vector3 strafeDest = transform.position + (sideDir * strafeDirection * 5f);
                targetDestination = Vector3.Lerp(transform.position, strafeDest, Time.deltaTime * 2f);
            }

            NavMeshHit hit;
            if (NavMesh.SamplePosition(targetDestination, out hit, 10f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
            
            // 애니메이션 속도
            if (animator != null)
            {
                animator.SetFloat("Speed", agent.velocity.magnitude);
            }
        }
    }

    void FaceTarget()
    {
        Vector3 direction = (target.position - transform.position).normalized;
        direction.y = 0;
        Quaternion lookRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 5f);
    }

    void UseFireball()
    {
        fireballTimer = fireballCooldown;
        if (animator != null) animator.SetTrigger("Fireball_Q");

        if (fireballPrefab != null)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + Vector3.up;
            
            // 예측 사격 (Predictive Aiming)
            Vector3 targetPos = target.position;
            NavMeshAgent targetAgent = target.GetComponent<NavMeshAgent>();
            
            if (targetAgent != null)
            {
                float projSpeed = 50f; // Projectile.cs의 기본값
                Projectile projComp = fireballPrefab.GetComponent<Projectile>();
                if (projComp != null) projSpeed = projComp.speed;

                Vector3 targetVel = targetAgent.velocity;
                Vector3 relPos = target.position - spawnPos;
                
                // Intercept time calculation
                float a = Vector3.Dot(targetVel, targetVel) - (projSpeed * projSpeed);
                float b = 2f * Vector3.Dot(relPos, targetVel);
                float c = Vector3.Dot(relPos, relPos);

                float det = b * b - 4f * a * c;
                if (det > 0)
                {
                    float t1 = (-b + Mathf.Sqrt(det)) / (2f * a);
                    float t2 = (-b - Mathf.Sqrt(det)) / (2f * a);
                    float t = Mathf.Max(t1, t2) > 0 ? (Mathf.Min(t1, t2) > 0 ? Mathf.Min(t1, t2) : Mathf.Max(t1, t2)) : -1;

                    if (t > 0)
                    {
                        targetPos = target.position + targetVel * t;
                    }
                }
            }

            Vector3 dir = (targetPos - spawnPos).normalized;
            dir.y = 0; // 평면 발사
            
            GameObject fireball = Instantiate(fireballPrefab, spawnPos, Quaternion.LookRotation(dir));
            
            // 본인과 충돌하지 않도록 태그 설정
            Projectile proj = fireball.GetComponent<Projectile>();
            if (proj != null) proj.senderTag = "Enemy";
        }
    }

    void UseTeleport()
    {
        teleportTimer = teleportCooldown;
        if (animator != null) animator.SetTrigger("Teleport_F");

        // 랜덤한 방향으로 후퇴
        Vector3 randomDir = Random.insideUnitSphere * 10f;
        randomDir += transform.position;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDir, out hit, 10f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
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

    void UpdateUI()
    {
        if (healthBarFill != null)
        {
            float targetFill = currentHealth / maxHealth;
            visualHealthFill = Mathf.Lerp(visualHealthFill, targetFill, Time.deltaTime * 5f);
            healthBarFill.fillAmount = visualHealthFill;

            // 체력바 가시성 (풀 피면 숨기기 - 선택사항)
            // healthBarFill.transform.parent.gameObject.SetActive(currentHealth < maxHealth);

            // 체력바가 항상 카메라를 보게 함 (Billboard)
            if (Camera.main != null)
            {
                Transform parent = healthBarFill.transform.parent;
                parent.LookAt(parent.position + Camera.main.transform.rotation * Vector3.forward, Camera.main.transform.rotation * Vector3.up);
            }
        }
    }

    void Die()
    {
        Debug.Log("Enemy Died!");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver(true); // Player Wins
        }
        Destroy(gameObject);
    }
}
