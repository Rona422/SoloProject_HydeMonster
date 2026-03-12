using System.Collections;
using System.IO;
using UnityEngine;
public class ScreenShotManager : SingletonMonoBehaviour<ScreenShotManager>
{
    [SerializeField]
    private GameObject cameraMode;
    private bool screenshotting;
    [SerializeField]
    private SeDef ScreenShotSE;
    protected override void Awake()
    {
        base.Awake();
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F11))
        {
            cameraMode.SetActive(!cameraMode.activeSelf);
        }
        if (Input.GetKeyDown(KeyCode.F12))
        {
            AudioManager.instance.PlaySE(ScreenShotSE);
            TryTakeScreenshot();
        }
    }
    private void TryTakeScreenshot()
    {
        if (cameraMode == null) return;
        if (!cameraMode.activeSelf) return;
        if (screenshotting) return;

        screenshotting = true;
        string dir = Path.Combine(Application.persistentDataPath, "Screenshot");
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        CoroutineRunner.instance.Run(ScreenShotCoroutine(dir));
    }
    private IEnumerator ScreenShotCoroutine(string dir)
    {
        yield return new WaitForEndOfFrame();
        System.GC.Collect();
        // 上書き防止：時刻でファイル名を作る
        string filePath = Path.Combine(
            dir,
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"
        );
        ScreenCapture.CaptureScreenshot(filePath);
        Debug.Log(filePath);
        screenshotting = false;
    }
}
