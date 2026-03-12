using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using UnityEngine.Video;

public class StartDirector : BaseScene
{
    [Header("次シーン")]
    [SerializeField]
    private string m_NextSceneName = "GameFastScene";

    [Header("スタート画面")]
    [SerializeField]
    private GameObject StartScreen;
    [Header("スタートBGM")]
    [SerializeField]
    private BgmDef StartBGM;
    [Header("スタート画面でのエフェクト動画")]
    [SerializeField]
    private VideoPlayer EffectMovie;

    [Header("フラッシュ用白背景")]
    [SerializeField]
    private Image WhiteBackSheet;

    private bool isLoadingStarted = false;
    protected override void Awake()
    {
        base.Awake(); // BaseScene: シングルトン登録 + currentScene 設定

        if (EffectMovie == null)
        {
            Debug.LogError("[TitleDirector] OpeningPlayer is null", this);
        }
        else
        {
            // 起動時は停止＆非表示（必要ならInspectorで制御してもOK）
            EffectMovie.playOnAwake = false;
            EffectMovie.gameObject.SetActive(false);
        }
    }
    private void Start()
    {
        // スタートフロー開始
        CoroutineRunner.instance.Run(StartFlow());
    }
    private IEnumerator StartFlow()
    {
        yield return StartCoroutine(ActiveStartScreen());
        yield return new WaitForSeconds(0.1f);
        // Load入力判定へ
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        yield return new WaitUntil(() => isLoadingStarted);
        // ゲーム開始演出（フラッシュが極限値に行ったらロード開始）
        yield return StartCoroutine(GameStart());
    }
    // スタート画面表示
    private IEnumerator ActiveStartScreen()
    {
        if (EffectMovie == null)
        {
            yield break;
        }
        // 白背景フラッシュ
        yield return FlashWhiteSheet(0.5f, 0.4f);
        // Effect動画動画表示＆再生開始
        EffectMovie.gameObject.SetActive(true);
        AudioManager.instance.PlayBGM(StartBGM);
        StartScreen.SetActive(true);
        // エフェクト再生
        {
            EffectMovie.Stop();
            EffectMovie.Prepare();
            EffectMovie.Play();
        }
        // 再生完了 or スキップまで待機
        while (EffectMovie.isPlaying)
        {
            yield return null;
        }


    }
    // スタート画面の後処理とゲーム開始
    private IEnumerator GameStart()
    {
        //画面非表示
        AudioManager.instance.StopBGM();
        StartScreen.SetActive(false);
        // エフェクト動画停止＆非表示
        {
            EffectMovie.Pause();
            EffectMovie.Stop();
            EffectMovie.gameObject.SetActive(false);
        }
        //  次シーンロード開始
        if (string.IsNullOrEmpty(m_NextSceneName))
        {
            yield break;
        }
        LoadManager.instance.StartLoading(m_NextSceneName);
    }
    // 白背景フラッシュ
    private IEnumerator FlashWhiteSheet(float _DurationFadeIn, float _DurationFadeOut)
    {
        if (WhiteBackSheet == null)
        {
            yield break;
        }

        float fadeIn = Mathf.Max(0f, _DurationFadeIn);
        float fadeOut = Mathf.Max(0f, _DurationFadeOut);

        var c = WhiteBackSheet.color;
        float baseAlpha = c.a;
        // フェードイン（待つ）
        if (fadeIn > 0f)
        {
            yield return CoroutineRunner.instance.LerpValue<float>(
                v =>
                {
                    var cc = WhiteBackSheet.color;
                    cc.a = v;
                    WhiteBackSheet.color = cc;
                },
                0f,
                1f,
                fadeIn,
                Mathf.Lerp);
        }
        else
        {
            c.a = 1f;
            WhiteBackSheet.color = c;
            yield return null;
        }
        // フェードアウト（待たずに並走）
        if (fadeOut > 0f)
        {
            StartCoroutine(CoroutineRunner.instance.LerpValue<float>(
                v =>
                {
                    var cc = WhiteBackSheet.color;
                    cc.a = v;
                    WhiteBackSheet.color = cc;
                },
                1f,
                0f,
                fadeOut,
                Mathf.Lerp));
        }
        else
        {
            c.a = 0f;
            WhiteBackSheet.color = c;
        }
    }
    public void IsLoadingStarted()
    {
        isLoadingStarted = true;
    }
}
