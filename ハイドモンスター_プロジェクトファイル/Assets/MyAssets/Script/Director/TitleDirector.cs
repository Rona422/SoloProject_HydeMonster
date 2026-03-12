using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

public class TitleDirector : BaseScene
{
    [Serializable]
    public struct DisplayEntry
    {
        [Header("表示対象名")]
        public string m_ImageName;
        [Header("表示対象")]
        public Image m_Image;
        [Header("表示時SE")]
        public SeDef m_Sound;
        [Header("フェードイン秒")]
        public float m_FadeInTime;
        [Header("表記時間秒")]
        public float m_DisplayTime;
        [Header("フェードアウト秒")]
        public float m_FadeOutTime;
    }
    [Header("次シーン")]
    [SerializeField]
    private string m_NextSceneName = "TitleSecondScene";
    
    [SerializeField]
    private float m_ShowCoolTime = 1.0f;
    [SerializeField]
    private List<DisplayEntry> m_DisplayEntries = new();
    protected override void Awake()
    {
        base.Awake(); // BaseScene: シングルトン登録 + currentScene 設定
        // 表記用Imageは起動時非表示
        // 後ろから走査して、Image未設定の要素は削除
        for (int i = m_DisplayEntries.Count - 1; i >= 0; i--)
        {
            var e = m_DisplayEntries[i];
            if (e.m_Image == null)
            {
                m_DisplayEntries.RemoveAt(i);
                continue;
            }
            e.m_Image.gameObject.SetActive(false);
        }
    }
    private void Start()
    {
        // タイトルフロー開始
        CoroutineRunner.instance.Run(TitleFlow());
    }
    // タイトルフロー
    private IEnumerator TitleFlow()
    {
        for (int i = 0; i < m_DisplayEntries.Count; i++)
        {
            Debug.Log(m_DisplayEntries[i].m_ImageName);
            // 各表示間のクールタイム
            yield return new WaitForSeconds(m_ShowCoolTime);
            // 再生するSEがあれば再生
            if (m_DisplayEntries[i].m_Sound != null)
            {
                AudioManager.instance.PlaySE(m_DisplayEntries[i].m_Sound);
            }
            // 表示処理
            yield return CoroutineRunner.instance.Run(ShowNameImage(m_DisplayEntries[i]));
            // 再生しているSEがあれば停止
            if (m_DisplayEntries[i].m_Sound != null)
            {
                AudioManager.instance.StopSE(m_DisplayEntries[i].m_Sound);
            }
        }
        // ロードしてシーン遷移する処理を発火
        if (string.IsNullOrEmpty(m_NextSceneName))
        {
            yield break;
        }
        SceneController.instance.SceneChange(m_NextSceneName);
    }
    // ネーム表示（ブラックイン→表記→ブラックアウト、入力でスキップ）
    private IEnumerator ShowNameImage(DisplayEntry _Entry)
    {
        Image img = _Entry.m_Image;
        // スキップフラグ初期化
        bool isSkip = false;
        // 入力購読（何か入力があったらスキップフラグを立てる）
        IDisposable listener = InputSystem.onAnyButtonPress.CallOnce(_ => isSkip = true);
        // ネーム画像表示
        img.gameObject.SetActive(true);

        // 元の色（アルファは維持して、RGBの明度だけを変える）
        var baseColor = img.color;
        var black = new Color(0f, 0f, 0f, baseColor.a);
        // 黒から開始（明度0）
        img.color = black;

        // ブラックイン（黒→元の色）
        float fadeIn = Mathf.Max(0f, _Entry.m_FadeInTime);
        if (fadeIn > 0f)
        {
            var cFrom = black;
            var cTo = baseColor;
            // Skip対応のため自前で刻む（補間そのものはLerpValueを使用）
            float seg = Mathf.Min(0.05f, fadeIn);
            for (float t = 0f; t < fadeIn; t += seg)
            {
                if (isSkip) break;
                float remain = Mathf.Min(seg, fadeIn - t);
                var start = img.color;
                float startAlpha = baseColor.a;
                yield return CoroutineRunner.instance.LerpValue<Color>(
                    v => img.color = new Color(v.r, v.g, v.b, startAlpha),
                    start,
                    Color.Lerp(cFrom, cTo, Mathf.Clamp01((t + remain) / Mathf.Max(0.0001f, fadeIn))),
                    remain,
                    Color.Lerp);
            }
        }
        // 完全に元の色に（1フレーム確定）
        img.color = baseColor;
        yield return null;
        // 表記時間
        float displayTime = Mathf.Max(0f, _Entry.m_DisplayTime);
        for (float t = 0f; t < displayTime;)
        {
            if (isSkip) break;
            t += Time.deltaTime;
            yield return null;
        }

        // ブラックアウト（元の色→黒）
        float fadeOut = Mathf.Max(0f, _Entry.m_FadeOutTime);
        if (fadeOut > 0f)
        {
            var cFrom = baseColor;
            var cTo = black;
            float seg = Mathf.Min(0.05f, fadeOut);
            for (float t = 0f; t < fadeOut; t += seg)
            {
                if (isSkip) break;
                float remain = Mathf.Min(seg, fadeOut - t);
                var start = img.color;
                float startAlpha = baseColor.a;
                yield return CoroutineRunner.instance.LerpValue<Color>(
                    v => img.color = new Color(v.r, v.g, v.b, startAlpha),
                    start,
                    Color.Lerp(cFrom, cTo, Mathf.Clamp01((t + remain) / Mathf.Max(0.0001f, fadeOut))),
                    remain,
                    Color.Lerp);
            }
        }
        // スキップ含め最終的に黒
        img.color = black;
        // ネーム画像非表示
        img.gameObject.SetActive(false);
        // 入力購読破棄
        listener.Dispose();
    }
}
