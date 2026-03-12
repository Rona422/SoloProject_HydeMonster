using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : SingletonMonoBehaviour<AudioManager>
{
    [Header("必ずScene上から参照させる（ビルド同梱の要）")]
    [SerializeField] private AudioDataBase database;

    [Header("SE設定")]
    [SerializeField] private int seVoices = 12;

    [Header("BGMフェード秒")]
    [SerializeField] private float bgmFadeTime = 0.8f;

    private AudioSource bgmA;
    private AudioSource bgmB;
    private bool bgmUsingA = true;
    private Coroutine bgmRoutine;

    private List<AudioSource> sePool;
    private int sePoolIndex = 0;

    // 「同じSeDefの再生中を追跡」用（Unique/Replaceの制御）
    private readonly Dictionary<SeDef, List<AudioSource>> sePlayingByDef = new();

    protected override void Awake()
    {
        base.Awake();

        // BGM 2ソース
        bgmA = gameObject.AddComponent<AudioSource>();
        bgmB = gameObject.AddComponent<AudioSource>();
        SetupBgmSource(bgmA);
        SetupBgmSource(bgmB);

        // SE プール
        sePool = new List<AudioSource>(seVoices);
        for (int i = 0; i < seVoices; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = false;
            sePool.Add(s);
        }

        if (database == null)
            Debug.LogError("AudioDatabase が AudioManager に設定されていません（ビルド同梱されない可能性）");
    }

    private void SetupBgmSource(AudioSource s)
    {
        s.playOnAwake = false;
        s.loop = true;
        s.volume = 0f;
    }

    // -------------------------
    // SE
    // -------------------------
    public void PlaySE(SeDef se)
    {
        if (se == null || se.clip == null) return;
        // 同時数制限（SeDef単位）
        if (se.maxSimultaneous >= 0)
        {
            int playing = CountPlaying(se);
            if (playing >= se.maxSimultaneous)
            {
                if (se.playMode == SePlayMode.Replace || (se.playMode == SePlayMode.UniquePerDef && se.replaceIfPlaying))
                    StopOldest(se);
                else
                    return; // これ以上鳴らさない
            }
        }
        // UniquePerDef
        if (se.playMode == SePlayMode.UniquePerDef && IsPlaying(se))
        {
            if (!se.replaceIfPlaying) return;
            StopAll(se);
        }
        var src = GetNextSeSource();
        // Replace（「今選ばれたsrc」に乗ってる音を止めるだけ）
        if (se.playMode == SePlayMode.Replace && src.isPlaying)
            src.Stop();
        src.pitch = se.pitch;
        // ★ PlayOneShotの方が「同じsrcでも重ねられる」のでLayer向き
        // Replace/Uniqueの時は clip直指定で管理しやすい
        if (se.playMode == SePlayMode.Layer)
        {
            src.PlayOneShot(se.clip, se.volume);
            TrackPlaying(se, src);
            StartCoroutine(UntrackWhenDone(se, src, se.clip.length / Mathf.Max(0.01f, Mathf.Abs(se.pitch))));
        }
        else
        {
            src.clip = se.clip;
            src.volume = se.volume;
            src.Play();
            TrackPlaying(se, src);
            StartCoroutine(UntrackWhenDone(se, src, se.clip.length / Mathf.Max(0.01f, Mathf.Abs(se.pitch))));
        }
    }
    public void StopSE(SeDef se)
    {
        if (se == null) return;

        if (!sePlayingByDef.TryGetValue(se, out var list)) return;

        foreach (var src in list)
            if (src != null) src.Stop();

        list.Clear();
        sePlayingByDef.Remove(se);
    }
    private AudioSource GetNextSeSource()
    {
        var src = sePool[sePoolIndex];
        sePoolIndex = (sePoolIndex + 1) % sePool.Count;
        return src;
    }

    private void TrackPlaying(SeDef se, AudioSource src)
    {
        if (!sePlayingByDef.TryGetValue(se, out var list))
        {
            list = new List<AudioSource>();
            sePlayingByDef[se] = list;
        }
        if (!list.Contains(src)) list.Add(src);
    }

    private IEnumerator UntrackWhenDone(SeDef se, AudioSource src, float duration)
    {
        yield return new WaitForSeconds(duration);
        if (sePlayingByDef.TryGetValue(se, out var list))
        {
            list.Remove(src);
            if (list.Count == 0) sePlayingByDef.Remove(se);
        }
    }

    private bool IsPlaying(SeDef se) => CountPlaying(se) > 0;

    private int CountPlaying(SeDef se)
    {
        if (!sePlayingByDef.TryGetValue(se, out var list)) return 0;
        // 停止済みが残ってる可能性があるので掃除
        for (int i = list.Count - 1; i >= 0; i--)
            if (list[i] == null || !list[i].isPlaying) list.RemoveAt(i);
        return list.Count;
    }

    private void StopAll(SeDef se)
    {
        if (!sePlayingByDef.TryGetValue(se, out var list)) return;
        foreach (var s in list) if (s != null) s.Stop();
        list.Clear();
        sePlayingByDef.Remove(se);
    }

    private void StopOldest(SeDef se)
    {
        if (!sePlayingByDef.TryGetValue(se, out var list) || list.Count == 0) return;
        var s = list[0];
        if (s != null) s.Stop();
        list.RemoveAt(0);
        if (list.Count == 0) sePlayingByDef.Remove(se);
    }

    // -------------------------
    // BGM（2ソースでクロスフェード）
    // -------------------------
    public void PlayBGM(BgmDef bgm, float? fadeTime = null)
    {
        if (bgm == null || bgm.clip == null) return;

        float ft = fadeTime ?? bgmFadeTime;
        if (bgmRoutine != null) StopCoroutine(bgmRoutine);
        bgmRoutine = StartCoroutine(CrossFadeBgm(bgm, ft));
    }

    public void StopBGM(float? fadeTime = null)
    {
        float ft = fadeTime ?? bgmFadeTime;
        if (bgmRoutine != null) StopCoroutine(bgmRoutine);
        bgmRoutine = StartCoroutine(FadeOutAndStop(ft));
    }

    private IEnumerator CrossFadeBgm(BgmDef bgm, float fadeTime)
    {
        var from = bgmUsingA ? bgmA : bgmB;
        var to = bgmUsingA ? bgmB : bgmA;

        // 同じ曲で既に鳴ってるなら何もしない（好みで）
        if (from.isPlaying && from.clip == bgm.clip) yield break;

        to.Stop();
        to.clip = bgm.clip;
        to.loop = bgm.loop;
        to.volume = 0f;
        to.Play();

        float t = 0f;
        float fromStart = from.volume;
        float toTarget = bgm.volume;

        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            float a = fadeTime <= 0f ? 1f : Mathf.Clamp01(t / fadeTime);
            from.volume = Mathf.Lerp(fromStart, 0f, a);
            to.volume = Mathf.Lerp(0f, toTarget, a);
            yield return null;
        }

        from.volume = 0f;
        from.Stop();
        to.volume = toTarget;

        bgmUsingA = !bgmUsingA;
        bgmRoutine = null;
    }

    private IEnumerator FadeOutAndStop(float fadeTime)
    {
        var a = bgmA;
        var b = bgmB;

        float startA = a.volume;
        float startB = b.volume;

        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            float x = fadeTime <= 0f ? 1f : Mathf.Clamp01(t / fadeTime);
            a.volume = Mathf.Lerp(startA, 0f, x);
            b.volume = Mathf.Lerp(startB, 0f, x);
            yield return null;
        }

        a.volume = 0f; b.volume = 0f;
        a.Stop(); b.Stop();
        bgmRoutine = null;
    }
}