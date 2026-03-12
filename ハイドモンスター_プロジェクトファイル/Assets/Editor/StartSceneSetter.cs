#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class StartSceneSetter
{
    [MenuItem("Tools/PlayMode/Set Start Scene From Selection")]
    private static void SetStartSceneFromSelection()
    {
        var sceneAsset = Selection.activeObject as SceneAsset;
        if (sceneAsset == null)
        {
            Debug.LogError("SceneAssetを選択してください（Projectウィンドウでシーンを選択）");
            return;
        }
        EditorSceneManager.playModeStartScene = sceneAsset;
        Debug.Log($"PlayModeStartScene に設定しました: {sceneAsset.name}");
    }
    [MenuItem("Tools/PlayMode/Clear Start Scene")]
    private static void ClearStartScene()
    {
        EditorSceneManager.playModeStartScene = null;
        Debug.Log("PlayModeStartScene をクリアしました。");
    }
}
#endif