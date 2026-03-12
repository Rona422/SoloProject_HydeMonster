using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Audio Database")]
public class AudioDataBase : ScriptableObject
{
    public List<SeDef> seList = new();
    public List<BgmDef> bgmList = new();
}
