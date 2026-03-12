using UnityEngine;
using UnityEngine.UI;
using System.Collections;
public class FadeInWithFadeOut : MonoBehaviour
{
    [Header("動作")]
    [SerializeField] private bool loop = false;
    [SerializeField] private float loopIntervalSeconds = 0f;
    [Header("フェード設定")]
    [SerializeField] private float phaseInSeconds = 0.5f;
    [SerializeField] private float phaseOutSeconds = 0.5f;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;
    private Image image;
    private Coroutine runningCoroutine;
    // Active時に透明度初期化。
    void OnEnable()
    {
        if (!EnsureImage())
            return;

        SetAlpha(minAlpha);
        // 自動再生
        if (loop)
            runningCoroutine = StartCoroutine(LoopRoutine());
    }
    void Start()
    {
        EnsureImage();
    }
    private void OnDisable()
    {
        // 無効化されたらコルーチン停止
        StopRunningCoroutine();
    }
    public void PlayOnce()
    {
        if (!isActiveAndEnabled)
            return;
        // 既存のコルーチンを停止してから再生
        StopRunningCoroutine();
        runningCoroutine = StartCoroutine(PlayOnceRoutine());
    }

    public void Stop()
    {
        StopRunningCoroutine();
        SetAlpha(minAlpha);
    }

    // ループ再生用ルーチン
    private IEnumerator LoopRoutine()
    {
        while (true)
        {
            yield return PlayOnceRoutine();

            if (loopIntervalSeconds > 0f)
                yield return new WaitForSeconds(loopIntervalSeconds);
            else
                yield return null;
        }
    }
    private IEnumerator PlayOnceRoutine()
    {
        yield return Fade(minAlpha, maxAlpha, phaseInSeconds);
        yield return Fade(maxAlpha, minAlpha, phaseOutSeconds);
    }
    private IEnumerator Fade(float from, float to, float seconds)
    {
        if (seconds <= 0f)
        {
            SetAlpha(to);
            yield break;
        }

        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds));
            SetAlpha(a);
            yield return null;
        }

        SetAlpha(to);
    }
    private void SetAlpha(float alpha)
    {
        var c = image.color;
        c.a = Mathf.Clamp01(alpha);
        image.color = c;
    }

    private bool EnsureImage()
    {
        if (image != null)
            return true;

        image = GetComponent<Image>();
        if (image != null)
            return true;

        Debug.LogError($"{nameof(FadeInWithFadeOut)}:Imageコンポーネント前提のコンポーネント'{gameObject.name}'", this);
        enabled = false;
        return false;
    }
    private void StopRunningCoroutine()
    {
        if (runningCoroutine == null)
            return;

        StopCoroutine(runningCoroutine);
        runningCoroutine = null;
    }
}
