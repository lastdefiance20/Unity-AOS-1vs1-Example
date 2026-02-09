using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 50f;
    public float lifetime = 5f;

    void Start()
    {
        // 일정 시간 후 자동으로 파괴
        Destroy(gameObject, lifetime);
    }

    public float damage = 10f;
    public string senderTag; // 발사한 사람의 태그 (자신과 충돌하지 않기 위함)

    void Update()
    {
        // 전방으로 이동
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        OnTriggerEnter(collision.collider);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 발사한 본인과는 충돌 무시
        if (other.CompareTag(senderTag)) return;

        // 데미지 처리
        if (other.CompareTag("Enemy")) 
        {
            EnemyController enemy = other.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                Destroy(gameObject);
            }
        }
        else if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damage);
                Destroy(gameObject);
            }
        }
        // 그 외 장애물(벽 등)에 부딪히면 파괴
        else if (other.gameObject.layer != LayerMask.NameToLayer("Ignore Raycast"))
        {
            // 특정 태그가 없어도 벽이나 땅에 닿으면 사라지게 함
            // 단, 발사하는 주체(Player/Enemy) 자신과는 충돌하지 않도록 태그 체크 필수
            if (!other.CompareTag("Player") && !other.CompareTag("Enemy"))
            {
               Destroy(gameObject);
            }
        }
    }
}
