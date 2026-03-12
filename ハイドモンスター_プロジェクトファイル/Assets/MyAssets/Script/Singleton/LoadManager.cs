using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
[DisallowMultipleComponent]
public class LoadManager : SingletonMonoBehaviour<LoadManager>
{
    // ロードゲージの上に出てくるメッセージ候補
    [SerializeField]
    private List<string> m_CommentTexts = new ();
    // ロード時に見ることが出来るTipsテキスト候補
    [SerializeField]
    [TextArea]
    private List<string> m_TipsTexts = new();
    [Header("UI")]
    //ロード画面全部
    [SerializeField]
    private GameObject m_LoadUI;
    // ロードゲージ
    [SerializeField]
    private Image m_LoadGauge;
    // ロードメッセージテキスト領域
    [SerializeField]
    private TextMeshProUGUI m_LoadMessageText;
    // ロードチップステキスト領域
    [SerializeField]
    private TextMeshProUGUI m_LoadTipsText;
    // 内部状態
    private float m_TimeScaleBackup =1f; // 時間停止前のバックアップ
    [Header("最低表示時間（秒）")]
    [SerializeField]
    private float m_MinDisplayTime = 1f;
    protected override void Awake()
    {
        base.Awake();
        //参照必須チェック（以降は null チェックしない前提）
        if (m_LoadUI == null) Debug.LogError("[LoadManager] m_LoadUI is null", this);
        if (m_LoadGauge == null) Debug.LogError("[LoadManager] m_LoadGauge is null", this);
        if (m_LoadMessageText == null) Debug.LogError("[LoadManager] m_LoadMessageText is null", this);
        if (m_LoadTipsText == null) Debug.LogError("[LoadManager] m_LoadTipsText is null", this);
        // 初期メッセージ
        m_LoadMessageText.text = "Loading...";
        m_LoadTipsText.text = "No Hints,dammit";
        m_LoadGauge.fillAmount = 0f;
        m_LoadUI.SetActive(false);
    }
    // シーン名を受け取りロード開始
    public void StartLoading(string _SceneName)
    {
        if (string.IsNullOrEmpty(_SceneName))
        {
            Debug.LogError("[LoadManager] シーン名が空です。", this);
            return;
        }
        // ロード中なら警告
        if (m_LoadUI.activeSelf)
        {
            Debug.LogWarning($"[LoadManager]既にロード中です: {_SceneName}", this);
            return;
        }
        CoroutineRunner.instance.Run(UpdateLoading(_SceneName));
    }
    // ロード処理本体
    private IEnumerator UpdateLoading(string sceneName)
    {
        // ロード準備
        {
            // ロードUI を表示
            m_LoadUI.SetActive(true);
            // コメント / Tips をランダムで設定
            if (m_CommentTexts.Count > 0)
            {
                int idx = Random.Range(0, m_CommentTexts.Count);
                m_LoadMessageText.text = m_CommentTexts[idx] ?? string.Empty;
            }
            if (m_TipsTexts.Count > 0)
            {
                int tidx = Random.Range(0, m_TipsTexts.Count);
                m_LoadTipsText.text = m_TipsTexts[tidx] ?? string.Empty;
            }
            // ゲージ初期化
            m_LoadGauge.fillAmount = 0f;
        }
        // 時間停止
        m_TimeScaleBackup = Time.timeScale;
        Time.timeScale =0f;
        yield return null; //1フレーム待機
        // 非同期ロード開始
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[LoadManager] 非同期ロード開始に失敗: {sceneName}", this);
                Time.timeScale = m_TimeScaleBackup;
                m_LoadUI.SetActive(false);
                yield break;
            }
            op.allowSceneActivation = false;
            {
                // ロードゲージを更新
                {
                    float timer = 0f;
                    float invProgressScale = 1f / 0.9f;
                    while (true)
                    {
                        float realProgress = Mathf.Clamp01(op.progress * invProgressScale);
                        float timeProgress = Mathf.Clamp01(timer / m_MinDisplayTime);
                        // 実進捗と時間進捗の「遅い方」を採用
                        m_LoadGauge.fillAmount = Mathf.Min(realProgress, timeProgress);
                        // 表示100% =（実進捗100%）&&（時間進捗100%）
                        if (realProgress >= 1f && timeProgress >= 1f) break;
                        yield return null;
                        // 経過時間を更新
                        timer += Time.unscaledDeltaTime;
                    }
                }
                // フルゲージを反映
                {
                    m_LoadGauge.fillAmount = 1f;
                    yield return null;
                }
            }
            // シーンアクティベーションを許可
            op.allowSceneActivation = true;
            // シーン切り替え完了まで待機
            yield return new WaitUntil(() => op.isDone);
        }
        // 完了処理
        Time.timeScale = m_TimeScaleBackup;
        m_LoadUI.SetActive(false);
    }
}
