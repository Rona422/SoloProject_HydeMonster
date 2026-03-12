using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BaseScene : SingletonMonoBehaviour<BaseScene>
{
    // 現在のシーンの BaseScene シングルトン
    public static BaseScene Current => instance;
    public static T CurrentAs<T>() where T : BaseScene => instance as T;
    protected override void Awake()
    {
        // Singleton 登録（重複破棄）
        base.Awake();
        // SceneController にも現在シーンとして登録
        SceneController.instance.currentScene = this;
    }
}
