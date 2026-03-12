using UnityEngine;

[CreateAssetMenu(menuName = "Audio/BGM Definition")]
public class BgmDef : ScriptableObject
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    public bool loop = true;
}
