using UnityEngine;

public class FlashLightMove : MonoBehaviour
{
    [Header("プレイヤー本体")]
    [SerializeField] private Player player;
    [Header("追従設定")]
    [SerializeField] private Vector3 localOffset;
    [Header("遅れ(補間)")]
    [Min(0f)]
    [SerializeField] private float followLagSeconds = 0.1f;

    private Vector3 velocity;
    void Update()
    {
        if (player == null) return;
        // 回転追従
        float targetYaw = player.ViewRotation.eulerAngles.y;
        Quaternion target = Quaternion.Euler(0f, targetYaw, 0f);
        transform.rotation = SmoothDampQuaternion(transform.rotation, target, followLagSeconds);
    }
    private static Quaternion SmoothDampQuaternion(Quaternion current, Quaternion target, float smoothTime)
    {
        // 特殊ケース:スムース時間が0以下の場合は即座にターゲットへ
        if (smoothTime <= 0f)
            return target;

        float t = 1f - Mathf.Exp(-Time.deltaTime / smoothTime);
        return Quaternion.Slerp(current, target, t);
    }
}
