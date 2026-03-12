using UnityEngine;
public class WorldMarkerToUI : MonoBehaviour
{
    [Header("World")]
    [SerializeField] Transform target;
    [SerializeField] Vector3 worldOffset = Vector3.zero;

    [Header("UI")]
    [SerializeField] RectTransform icon; // Canvas上のImage
    [SerializeField] Camera cam;         // 通常 MainCamera

    [Header("Option")]
    // 画面端にクランプするか
    [SerializeField] bool clampToScreen = true;
    // 画面端からの余白ピクセル数
    [SerializeField] float edgePadding = 32f;
    // 初期化
    void Awake()
    {
        // ターゲット未設定なら自分自身
        if (target == null)
            target = transform;
    }
    void OnDisable()
    {
        // 自分が消えるならアイコン非表示
        if (icon != null)
            icon.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (!icon) return;
        if (!cam) cam = Camera.main;
        if (!cam)
        {
            icon.gameObject.SetActive(false);
            return;
        }
        // カメラ上での位置を取得
        Vector3 sp = cam.WorldToScreenPoint(target.position + worldOffset);
        //真後ろなら描画しない
        if (sp.z < 0)
        {
            icon.gameObject.SetActive(false);
            return;
        }
        // 画面外かどうか
        if (sp.x < 0 || sp.x > Screen.width || sp.y < 0 || sp.y > Screen.height)
        {
            // 画面端にクランプ
            if (clampToScreen)
            {
                sp.x = Mathf.Clamp(sp.x, edgePadding, Screen.width - edgePadding);
                sp.y = Mathf.Clamp(sp.y, edgePadding, Screen.height - edgePadding);
            }
            else
            {
                icon.gameObject.SetActive(false);
                return;
            }
        }
        // Overlay CanvasならこれでOK
        icon.position = sp;
        icon.gameObject.SetActive(true);
    }
}
