using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
public class GameDirector : BaseScene
{
    // イベント用カメラのパラメータ
    [Serializable]
    private struct EventCameraParams
    {
        [Header("イベント用カメラ")]
        public CinemachineCamera vcam;
        [Header("カメラが切り替わるまでの時間")]
        public float changeWaitTime;
        public IEnumerator Change(bool isChange)
        {
            if (vcam == null) yield break;
            vcam.Priority = isChange ? 20 : 0;
            yield return new WaitForSeconds(changeWaitTime);
        }
    }

    // 値を遷移させる用のパラメータ
    [Serializable]
    private struct LerpParams
    {
        [Header("対象オブジェクト")]
        public GameObject target;
        [Header("始点")]
        public float from;
        [Header("終点")]
        public float to;
        [Header("遷移にかかる時間")]
        public float seconds;
    }
    
    [Header("次シーン")]
    [SerializeField]
    private string m_NextSceneName = "TitleSecondScene";
    [Header("ゲームBGM")]
    [SerializeField]
    private BgmDef GameBGM;

    // それぞれのクエストクリア後に起こすEvent用の参照群
    [Header("\n\n\r\rクエスト関連")]
    #region Quest0Reference
    [Header("\n\rクエスト0：チュートリアル")]
    [Header("演出に使用するTextUI")]
    [SerializeField]
    private TextMeshProUGUI Event0Text;
    [Header("テキストが流れるときのSE")]
    [SerializeField]
    private SeDef Event0TextSE;
    [Header("テキストが流れ終わったときのSE")]
    [SerializeField]
    private SeDef Event0TextEndSE;
    [Header("化け物が出現するときの演出用文章群")]
    [SerializeField]
    private List<string> Event0TextList;
    #endregion

    #region Quest1Reference
    [Header("\n\rクエスト1：探索")]
    [SerializeField]
    private EventCameraParams Event1Camera;
    [Header("カメラを滞在させる時間")]
    [SerializeField]
    private float StayEvent1VcamTime = 2.0f;
    #endregion

    #region Quest2Reference
    [Header("\n\rクエスト2：大きな建物へ")]
    [Header("出現させる地図UI")]
    [SerializeField]
    private GameObject MapUI;
    [Header("地図UIが動くときのSE")]
    [SerializeField]
    private SeDef MapUIAppearSE;
    [Header("地図UIのY移動")]
    [SerializeField]
    private LerpParams MapUIMoveY;
    [Header("地図UIをとどめておく時間")]
    [SerializeField]
    private float MapUIStayTime = 2.0f;
    #endregion

    #region Quest3Reference
    [Header("\n\rクエスト3：脱出に挑戦")]
    [SerializeField]
    private EventCameraParams Event3Camera;
    [Header("回転（Z）")]
    [SerializeField]
    private LerpParams Event3RotateZ;
    [Header("SE")]
    [SerializeField]
    private SeDef Event3Sound;
    #endregion
    
    #region Quest4Reference
    [Header("\n\rクエスト4：脱出の手がかりを")]
    [Header("出現させるヒントUI")]
    [SerializeField]
    private GameObject HintUI;
    [Header("ヒントUIが動くときのSE")]
    [SerializeField]
    private SeDef HintUIAppearSE;
    [Header("ヒントUIのY移動")]
    [SerializeField]
    private LerpParams HintUIMoveY;
    [Header("ヒントUIをとどめておく時間")]
    [SerializeField]
    private float HintUIStayTime = 2.0f;
    #endregion

    #region Quest5Reference
    [Header("\n\rクエスト5：脱出の方法")]
    [SerializeField]
    private EventCameraParams Event5Camera;
    [Header("橋回転（Z）")]
    [SerializeField]
    private LerpParams BridgeRotateZ;
    [Header("橋の掛かる音")]
    [SerializeField]
    private SeDef BridgeSound;
    #endregion

    #region End
    [Header("\n\n\r\rゲーム終了時")]
    [SerializeField]
    private Player player;
    [SerializeField]
    private GameObject PushToTitle;
    [Header("リザルト前に非アクティブにするオブジェクト群")]
    [SerializeField]
    private List<GameObject> ObjectList;
    #endregion

    #region LoseReference
    [Header("\n\n\r\rLose用参照群")]
    [Header("\n\r手から落とすオブジェクト")]
    [SerializeField]
    private GameObject FlashLight;
    [Header("落としてから倒れるまでの時間(秒)")]
    [SerializeField]
    private float FallToDownTime = 1.0f;
    [Header("\n\r敗北演出カメラ")]
    [SerializeField]
    public CinemachineCamera LoseVcam;
    [Header("たおれてからモンスターが可視化されるまでの時間(秒)")]
    [SerializeField]
    private float DownToVisibleTime = 1.0f;
    [Header("\n\r敗北後に可視化するモンスターのマテリアル")]
    [SerializeField]
    private Material MonsterMaterial;
    [Header("可視化にかかる時間(秒)")]
    [SerializeField]
    private float MonsterVisibleTime = 2f;
    [Header("\n\rLose用画面")]
    [SerializeField]
    private UnityEngine.UI.Image LoseScreen;
    [Header("Lose用画面のフェードイン時間(秒)")]
    [SerializeField]
    private float LoseScreenFadeInTime = 1.0f;
    [Header("Lose用画面の最終透過度")]
    [SerializeField]
    [UnityEngine.Range(0f, 1f)]
    private float LoseScreenFinalAlpha = 1.0f;
    [Header("\n\rLose画面文字")]
    [SerializeField]
    private UnityEngine.UI.Image LoseTextImage;
    [Header("Lose画面文字のサイズ遷移")]
    [SerializeField]
    private LerpParams LoseTextHeight;
    #endregion

    #region WinReference
    [Header("\n\rWin用参照群")]
    [Header("Win用画面")]
    [SerializeField]
    private GameObject WinScreen;
    private float GameTime = 0f;
    #endregion

    [SerializeField]
    public bool IsEndGame { private get; set; } = false;
    [SerializeField]
    public bool IsWin { private get; set; } = false;

    public void EventQuest(int questNumber)
    {
        // エネミー生成オブジェクトを生成
        if (EnemyGeneratorManager.instance != null)
            EnemyGeneratorManager.instance.SpawnOne();
        // クエスト番号に応じたイベント開始
        switch (questNumber)
        {
            case 0:
                CoroutineRunner.instance.Run(PlayEvent(Event0()));
                break;
            case 1:
                CoroutineRunner.instance.Run(PlayEvent(Event1()));
                break;
            case 2:
                CoroutineRunner.instance.Run(PlayEvent(Event2()));
                break;
            case 3:
                CoroutineRunner.instance.Run(PlayEvent(Event3()));
                break;
            case 4:
                CoroutineRunner.instance.Run(PlayEvent(Event4()));
                break;
            case 5:
                CoroutineRunner.instance.Run(PlayEvent(Event5()));
                break;
            default:
                break;
        }
    }

    private void Start()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        // スタートフロー開始
        CoroutineRunner.instance.Run(GameFlow());
        CoroutineRunner.instance.Run(Menuopen());
    }

    private IEnumerator Menuopen()
    {
        while (true)
        {
            yield return new WaitUntil(() => Input.GetKeyDown(KeyCode.Tab));
            if (Menu.instance != null)
            {
                GamePause(true);
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                Menu.instance.OpenMenu();
                yield return new WaitUntil(() => !Menu.instance.openMenu);
                GamePause(false);
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
        }
    }
    private IEnumerator GameFlow()
    {
        // スタート処理
        yield return CoroutineRunner.instance.Run(GameStart());
        yield return new WaitForSeconds(0.1f);

        //// ゲーム開始演出
        

        // ゲーム終了されるまで待機
        yield return new WaitUntil(() => IsEndGame);
        // ゲーム終了処理
        yield return CoroutineRunner.instance.Run(GameEnd());
        // スタートシーンへ戻る
        if (string.IsNullOrEmpty(m_NextSceneName))
        {
            yield break;
        }
        LoadManager.instance.StartLoading(m_NextSceneName);
    }
    // ゲーム開始
    private IEnumerator GameStart()
    {
        // プレイヤー操作有効化
        player.enabled = true;
        // Hide "PushToTitle" UI
        if (PushToTitle != null)
        {
            PushToTitle.SetActive(false);
        }
        // Materialの透明度を0に戻す
        if (MonsterMaterial != null)
        {
            var c = MonsterMaterial.color;
            c.a = 0f;
            MonsterMaterial.color = c;
        }
        // 敗北画面の透明度を0に設定
        if (LoseScreen != null)
        {
            var c = LoseScreen.color;
            c.a = 0f;
            LoseScreen.color = c;
            LoseScreen.gameObject.SetActive(false);
        }
        // 敗北文字非表示
        if (LoseTextImage != null)
        {
            var c = LoseTextImage.color;
            c.a = 0f;
            LoseTextImage.color = c;
            LoseTextImage.gameObject.SetActive(false);
        }
        // BGM再生
        if (GameBGM != null)
        {
            AudioManager.instance.PlayBGM(GameBGM);
        }
        yield return null;
    }
    // 指定のイベントを実行
    private IEnumerator PlayEvent(IEnumerator routine)
    {
        GamePause(true);
        yield return null;
        yield return CoroutineRunner.instance.Run(routine);
        GamePause(false);
    }
    // イベント0クリア
    private IEnumerator Event0()
    {
        if (Event0Text == null) yield break;
        yield return null;
        // テキスト表示SE再生
        AudioManager.instance.PlaySE(Event0TextSE);
        // 既存の文章は保存しておいて終了後に戻す
        string originalText = Event0Text.text;
        {
            // 文章を初期化
            Event0Text.text = "";
            // 文章を順番に表示
            foreach (var text in Event0TextList)
            {
                if (Event0Text != null)
                {
                    Event0Text.text += text;
                }
                yield return new WaitForSeconds(0.02f);
            }
        }
        // テキスト表示終了SE再生
        AudioManager.instance.PlaySE(Event0TextEndSE);
        yield return new WaitForSeconds(Event0TextEndSE.clip.length);
        yield return null;
        Event0Text.text = originalText;
    }
    // イベント1クリア
    private IEnumerator Event1()
    {
        // カメラ切り替え
        yield return Event1Camera.Change(true);
        yield return new WaitForSeconds(StayEvent1VcamTime);
        // カメラ切り替え
        yield return Event1Camera.Change(false);
    }
    // イベント2クリア
    private IEnumerator Event2()
    {
        // 地図UIを表示
        if (MapUIMoveY.target != null)
        {
            MapUIMoveY.target.SetActive(true);
            // 地図UIのY位置を遷移させる
            var rt = MapUIMoveY.target.GetComponent<RectTransform>();
            if (rt != null)
            {
                var pos = rt.anchoredPosition;
                pos.y = MapUIMoveY.from;
                rt.anchoredPosition = pos;
                // 地図UIのY位置を遷移させる+SE再生
                AudioManager.instance.PlaySE(MapUIAppearSE);
                CoroutineRunner.instance.Run(
                    CoroutineRunner.instance.LerpValue(
                        y =>
                        {
                            var p = rt.anchoredPosition;
                            p.y = y;
                            rt.anchoredPosition = p;
                        },
                        MapUIMoveY.from,
                        MapUIMoveY.to,
                        MapUIMoveY.seconds,
                        Mathf.Lerp
                    )
                );
                yield return new WaitForSeconds(MapUIMoveY.seconds);

                // 地図UIをとどめておく
                yield return new WaitForSeconds(MapUIStayTime);

                // 地図UIのY位置を元に戻す+SE再生
                AudioManager.instance.PlaySE(MapUIAppearSE);
                CoroutineRunner.instance.Run(
                    CoroutineRunner.instance.LerpValue(
                        y =>
                        {
                            var p = rt.anchoredPosition;
                            p.y = y;
                            rt.anchoredPosition = p;
                        },
                        MapUIMoveY.to,
                        MapUIMoveY.from,
                        MapUIMoveY.seconds,
                        Mathf.Lerp
                    )
                );
                yield return new WaitForSeconds(MapUIMoveY.seconds);
            }
            // 地図UIを非表示
            MapUIMoveY.target.SetActive(false);
        }
    }
    // イベント3クリア
    private IEnumerator Event3()
    {
        // カメラ切り替え
        yield return Event3Camera.Change(true);
        if (Event3RotateZ.target != null)
            Event3RotateZ.target.SetActive(true);
        // SE再生
        if (Event3Sound != null)
            AudioManager.instance.PlaySE(Event3Sound);
        // 角度を遷移させる
        if (Event3RotateZ.target != null)
        {
            CoroutineRunner.instance.Run(
                CoroutineRunner.instance.LerpValue(
                    a =>
                    {
                        var rot = Event3RotateZ.target.transform.rotation.eulerAngles;
                        rot.z = a;
                        Event3RotateZ.target.transform.rotation = Quaternion.Euler(rot);
                    },
                    Event3RotateZ.from,
                    Event3RotateZ.to,
                    Event3RotateZ.seconds,
                    Mathf.Lerp
                )
            );
        }
        yield return new WaitForSeconds(Event3RotateZ.seconds);
        if (Event3RotateZ.target != null)
            Event3RotateZ.target.SetActive(false);
        // カメラを元に戻す
        yield return Event3Camera.Change(false);
        yield return null;
    }
    // イベント4クリア
    private IEnumerator Event4()
    {
        // ヒントUIを表示
        if (HintUIMoveY.target != null)
        {
            HintUIMoveY.target.SetActive(true);
            // ヒントUIのY位置を遷移させる
            var rt = HintUIMoveY.target.GetComponent<RectTransform>();
            if (rt != null)
            {
                var pos = rt.anchoredPosition;
                pos.y = HintUIMoveY.from;
                rt.anchoredPosition = pos;

                // ヒントUIのY位置を遷移させる+SE再生
                if (HintUIAppearSE != null)
                    AudioManager.instance.PlaySE(HintUIAppearSE);

                CoroutineRunner.instance.Run(
                    CoroutineRunner.instance.LerpValue(
                        y =>
                        {
                            var p = rt.anchoredPosition;
                            p.y = y;
                            rt.anchoredPosition = p;
                        },
                        HintUIMoveY.from,
                        HintUIMoveY.to,
                        HintUIMoveY.seconds,
                        Mathf.Lerp
                    )
                );
                yield return new WaitForSeconds(HintUIMoveY.seconds);

                // ヒントUIをとどめておく
                yield return new WaitForSeconds(HintUIStayTime);

                // ヒントUIのY位置を元に戻す+SE再生
                if (HintUIAppearSE != null)
                    AudioManager.instance.PlaySE(HintUIAppearSE);

                CoroutineRunner.instance.Run(
                    CoroutineRunner.instance.LerpValue(
                        y =>
                        {
                            var p = rt.anchoredPosition;
                            p.y = y;
                            rt.anchoredPosition = p;
                        },
                        HintUIMoveY.to,
                        HintUIMoveY.from,
                        HintUIMoveY.seconds,
                        Mathf.Lerp
                    )
                );
                yield return new WaitForSeconds(HintUIMoveY.seconds);
            }
            // ヒントUIを非表示
            HintUIMoveY.target.SetActive(false);
        }
    }
    // イベント5クリア
    private IEnumerator Event5()
    {
        // カメラ切り替え
        yield return Event5Camera.Change(true);
        // 橋の掛かる音再生
        if (BridgeSound != null)
            {
            AudioManager.instance.PlaySE(BridgeSound);
            }
        // 橋の角度を遷移させる
        if (BridgeRotateZ.target != null)
        {
            CoroutineRunner.instance.Run(
                CoroutineRunner.instance.LerpValue(
                    a =>
                    {
                        var rot = BridgeRotateZ.target.transform.rotation.eulerAngles;
                        rot.z = a;
                        BridgeRotateZ.target.transform.rotation = Quaternion.Euler(rot);
                    },
                    BridgeRotateZ.from,
                    BridgeRotateZ.to,
                    BridgeRotateZ.seconds,
                    Mathf.Lerp
                )
            );
        }
        yield return new WaitForSeconds(BridgeRotateZ.seconds);
        // カメラを元に戻す
        yield return Event5Camera.Change(false);
        yield return null;
    }
    // ゲーム終了
    private IEnumerator GameEnd()
    {
        // ゲームプレイヤー操作無効化
        player.enabled = false;
        // ObjectListのオブジェクトを非アクティブにする
        foreach (var obj in ObjectList)
        {
            if (obj != null)
            {
                obj.SetActive(false);
            }
        }
        if (IsWin)
        {
            yield return CoroutineRunner.instance.Run(GameClear());
        }
        else
        {
            yield return CoroutineRunner.instance.Run(GameLose());
        }
        // 入力待機
        yield return new WaitForSeconds(1f);
        // "PushToTitle" UI表示して入力待機
        PushToTitle.SetActive(true);
        yield return CoroutineRunner.instance.Run(WaitForStartInput());
    }
    // ゲームオーバー
    private IEnumerator GameLose()
    {
        // Flashlightを手から落とす
        if (FlashLight != null)
        {
            FlashLight.AddComponent<Rigidbody>();
        }
        yield return new WaitForSeconds(0.3f);
        // カメラ演出
        if (LoseVcam != null)
        {
            LoseVcam.Priority = 20;
            LoseVcam.gameObject.AddComponent<Rigidbody>();
        }
        yield return new WaitForSeconds(1.0f);
        // モンスターを可視化
        if (MonsterMaterial != null)
        {
            var c = MonsterMaterial.color;
            CoroutineRunner.instance.Run(
                CoroutineRunner.instance.LerpValue(
                    a =>
                    {
                        var col = MonsterMaterial.color;
                        col.a = a;
                        MonsterMaterial.color = col;
                    },
                    c.a,
                    1f,
                    MonsterVisibleTime,
                    Mathf.Lerp
                )
            );
        }
        yield return new WaitForSeconds(MonsterVisibleTime);
        // 敗北画面をフェードイン
        if (LoseScreen != null)
        {
            LoseScreen.gameObject.SetActive(true);
            CoroutineRunner.instance.Run(
                CoroutineRunner.instance.LerpValue(
                    a =>
                    {
                        var c = LoseScreen.color;
                        c.a = a;
                        LoseScreen.color = c;
                    },
                    0f,
                    LoseScreenFinalAlpha,
                    LoseScreenFadeInTime,
                    Mathf.Lerp
                )
            );
        }
        // フェードインの半分の時間待機
        float waitTime = LoseScreenFadeInTime * 0.5f;
        yield return new WaitForSeconds(waitTime);
        // 敗北文字表示
        if (LoseTextImage != null)
        {
            LoseTextImage.gameObject.SetActive(true);
            // フェードイン
            float fadeSeconds = LoseTextHeight.seconds * 0.1f;
            CoroutineRunner.instance.Run(
                CoroutineRunner.instance.LerpValue(
                    a =>
                    {
                        var c = LoseTextImage.color;
                        c.a = a;
                        LoseTextImage.color = c;
                    },
                    0f,
                    1f,
                    fadeSeconds,
                    Mathf.Lerp
                )
            );
            // サイズ遷移
            var rt = LoseTextImage.rectTransform;
            if (rt != null)
            {
                var size = rt.sizeDelta;
                size.y = LoseTextHeight.from;
                rt.sizeDelta = size;
                CoroutineRunner.instance.Run(
                    CoroutineRunner.instance.LerpValue(
                        h =>
                        {
                            var s = rt.sizeDelta;
                            s.y = h;
                            rt.sizeDelta = s;
                        },
                        LoseTextHeight.from,
                        LoseTextHeight.to,
                        LoseTextHeight.seconds,
                        Mathf.Lerp
                    )
                );
            }
        }
        // yield return を別にする必要はないけどわかりやすくするため、外で待機
        yield return new WaitForSeconds(LoseTextHeight.seconds);
    }
    // ゲームクリア
    private IEnumerator GameClear()
    {
        // WinScreenを表示
        if (WinScreen != null)
        {
            WinScreen.SetActive(true);
        }
        yield return null;
    }
    //入力待機
    private IEnumerator WaitForStartInput()
    {
        // スキップフラグ初期化
        bool isSkip = false;
        // 入力購読（何か入力があったらロードフラグを立てる）
        IDisposable listener = InputSystem.onAnyButtonPress.CallOnce(_ => isSkip = true);
        // Load入力判定中フラグON
        yield return new WaitUntil(() => isSkip);
        // 入力購読破棄
        listener.Dispose();
    }
    // ゲーム停止or再生
    private void GamePause(bool isPaused)
    {
        // Playerのenabledを切り替える
        player.enabled = !isPaused;
        // 敵生成オブジェクトのenabledを切り替える
        if (EnemyGeneratorManager.instance != null)
            EnemyGeneratorManager.instance.SetPaused(isPaused);
    }
}
