using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Player : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Transform cameraPivot; // 上下回転（ピッチ）だけを担当する回転軸
    [SerializeField] private float mouseSensitivity = 2.0f; // マウス感度
    [SerializeField] private float pitchMin = -80f; // 視点の下限（下を向ける角度）
    [SerializeField] private float pitchMax = 80f; // 視点の上限（上を向ける角度）

    [Header("Move")]
    [SerializeField] private float moveSpeed = 3.5f; // 移動速度（NavMeshAgent.speedにも反映）
    [SerializeField] private float moveSpeedIsDash = 6f; // ダッシュ時の移動速度（NavMeshAgent.speedにも反映）
    [SerializeField] private float sampleMaxDistance = 0.8f; // NavMesh外に出ないように吸着する許容距離
    [SerializeField] private int areaMask = NavMesh.AllAreas; // 移動可能なNavMesh Areaマスク
    private bool isDashing; // ダッシュ中かどうか

    public enum DashMode
    {
        Hold,
        Switch
    }
    [Header("Dash")]
    public DashMode dashMode = DashMode.Hold;
    
    [Header("Stamina")]
    public float stamina { get; private set; }// 現在のスタミナ
    public float staminaMax { get; private set; } = 10f;
    [SerializeField] private float staminaDrainPerSecond = 1.5f;// ダッシュ中のスタミナ減少量
    [SerializeField] private float staminaRegenPerSecond = 1.0f;// ダッシュしていないときのスタミナ回復量
    [SerializeField] private float staminaRegenDelaySeconds = 0.5f;
    private float staminaRegenDelayTimer;// ダッシュ停止後、スタミナ回復が始まるまでの遅延タイマー

    private NavMeshAgent agent; // NavMesh上の移動を担うエージェント
    
    // 内部制御用
    private float yaw;   // 水平（本体）
    private float pitch; // 垂直（カメラ）
    // 外部公開用（視線）
    public Quaternion ViewRotation { get; private set; }
    public Vector3 ViewForward => ViewRotation * Vector3.forward;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>(); // 必須コンポーネント取得

        // NavMeshAgentは位置だけ更新、回転は自前（FPSなので常に自分で向きを決める）
        agent.updatePosition = true; // 位置更新はAgentに任せる
        agent.updateRotation = false; // 回転更新は自前（マウス視点）

        agent.speed = moveSpeed; // Agent側の移動スピード設定
        isDashing = false;
        stamina = staminaMax;
        // カーソル固定（必要なら外してOK）
        Cursor.lockState = CursorLockMode.Locked; // 画面中央にロック
        Cursor.visible = false; // カーソル非表示
    }

    void Update()
    {
        if (!agent || !agent.isOnNavMesh) return; // Agentが無い/未配置なら何もしない
        if (cameraPivot == null) return; // 視点軸が無い場合も何もしない
        UpdateLook();
        UpdateDashState();
        UpdateStamina();
        UpdateMove();
    }
    // マウス入力から視点回転を更新する
    void UpdateLook()
    {
        float mx = Input.GetAxis("Mouse X") * mouseSensitivity; // 左右マウス移動量
        float my = Input.GetAxis("Mouse Y") * mouseSensitivity; // 上下マウス移動量
        // ヨー更新
        yaw += mx;
        // ピッチ更新
        pitch -= my;
        pitch = Mathf.Clamp(pitch, pitchMin, pitchMax); // 上下の向き過ぎ防止
        // カメラの回転（ヨー＋ピッチ）をまとめて適用
        cameraPivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        // 視線用の合成回転（ワールド回転として外部公開）
        ViewRotation = cameraPivot.rotation;
    }
    // WASD入力から移動を更新する
    void UpdateMove()
    {
        float h = Input.GetAxisRaw("Horizontal"); // A/D（左右）入力
        float v = Input.GetAxisRaw("Vertical"); // W/S（前後）入力
        // 入力ベクトル
        Vector3 input = new Vector3(h, 0f, v); // XZのみを使う
        // 入力が無いなら停止
        if (input.sqrMagnitude < 1e-6f)
        {
            agent.isStopped = true;
            return;
        }
        // 入力があるので移動可能にする
        else
        {
            agent.isStopped = false;
            // 入力をカメラ基準の移動方向に変換
            Vector3 dir;
            // カメラのヨーを基準に移動
            {
                Vector3 camForward = cameraPivot.forward;
                camForward.y = 0f; // 高さ成分を消して水平移動にする
                camForward.Normalize(); // 長さを1にする
                Vector3 camRight = cameraPivot.right; // カメラの右方向
                camRight.y = 0f; // 高さ成分を消して水平移動にする
                camRight.Normalize(); // 長さを1にする
                dir = (camForward * v + camRight * h).normalized;
            }
            // 移動処理
            Vector3 from = transform.position; // 現在位置
            Vector3 desiredMove = dir * (agent.speed * Time.deltaTime); // このフレームで進みたい量
            Vector3 candidate = from + desiredMove; // 進みたい先の位置
            // NavMesh上に補正
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleMaxDistance, areaMask)) // 近傍のNavMesh上の点を探す
            {
                Vector3 delta = hit.position - from; // NavMesh上の補正後位置との差分
                delta.y = 0f; // 高さは固定
                agent.Move(delta); // Agentを差分移動（SetDestinationより軽く、WASD向き）
            }
            else
            {
                // 外に出そうなら止める（滑らせたいならここを改造）
                agent.Move(Vector3.zero); // 移動しない
            }
        }
	}
    // ダッシュ状態の更新
    private void UpdateDashState()
    {
        switch (dashMode)
        {
            case DashMode.Hold:
                UpdateDashStateHold();
                break;
            case DashMode.Switch:
                UpdateDashStateSwitch();
                break;
        }
    }
    private void UpdateDashStateHold()
    {
        isDashing = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) && stamina > 0f;
    }
    private void UpdateDashStateSwitch()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            isDashing = !isDashing;
        // スタミナ切れでダッシュ停止
        isDashing = false;
    }
    private void ApplyDash()
    {
        if (isDashing)
        {
            agent.speed = moveSpeedIsDash;
        }
        else
        {
            agent.speed = moveSpeed;
        }
    }
    // スタミナの更新
    private void UpdateStamina()
    {
        // ダッシュ中はスタミナを減らす
        if (isDashing)
        {
            stamina -= staminaDrainPerSecond * Time.deltaTime;
            if (stamina < 0f)
            {
                // スタミナ切れ
                stamina = 0f;
                // スタミナ切れでダッシュ停止
                isDashing = false;
            }
            else
            {
                // ダッシュ継続
                isDashing = true;
            }
            // スタミナ回復の遅延タイマーをリセット
            staminaRegenDelayTimer = staminaRegenDelaySeconds;
        }
        // ダッシュしていないときはスタミナを回復する
        else
        {
            // 遅延タイマーが残っている間は回復しない
            if (staminaRegenDelayTimer > 0f)
            {
                staminaRegenDelayTimer -= Time.deltaTime;
            }
            // スタミナが最大未満なら回復する
            else if (stamina < staminaMax)
            {
                stamina += staminaRegenPerSecond * Time.deltaTime;
                if (stamina > staminaMax) stamina = staminaMax;
            }
        }
        ApplyDash();
    }
}
