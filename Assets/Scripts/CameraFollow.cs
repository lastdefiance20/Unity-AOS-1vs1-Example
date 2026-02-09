using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;       // 따라다닐 대상 (Player)
    public float smoothSpeed = 0.125f;  // 따라가는 속도 (0 ~ 1 사이, 낮을수록 부드러움)
    public Vector3 offset;         // 플레이어와 카메라 사이의 거리

    void Start()
    {
        // [꿀팁] 게임 시작할 때, 현재 씬 뷰에서 잡아놓은 거리 차이를 자동으로 계산해서 저장함
        // 즉, Inspector에서 일일이 숫자를 적을 필요가 없음!
        if (target != null)
            offset = transform.position - target.position;
    }

    // [중요] 카메라는 항상 LateUpdate를 씁니다.
    // 이유: Player가 Update에서 먼저 다 움직인 뒤에 -> 카메라가 그 위치로 이동해야 덜덜 떨리지 않음
    void LateUpdate()
    {
        if (target == null) return;

        // 1. 목표 위치 계산 (플레이어 위치 + 아까 저장한 거리)
        Vector3 desiredPosition = target.position + offset;
        
        // 2. 부드럽게 이동 (Lerp 기능 사용)
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        
        // 3. 실제 이동 적용
        transform.position = smoothedPosition;
    }
}