using UnityEngine;

public enum SePlayMode
{
    Layer,          // 同時に重ねる（PlayOneShot的）
    Replace,        // 上書き（同時に鳴ってたら止めて再生）
    UniquePerDef,   // 同じSeDefは同時に1つまで（再生中なら無視 or 上書き）
}
[CreateAssetMenu(menuName = "Audio/SE Definition")]
public class SeDef : ScriptableObject
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    [Range(-3f, 3f)] public float pitch = 1f;

    public SePlayMode playMode = SePlayMode.Layer;

    [Header("同時発音制限（-1で無制限）")]
    public int maxSimultaneous = -1;

    [Header("UniquePerDefの時：再生中なら上書きするか")]
    public bool replaceIfPlaying = true;
}
