using UnityEngine;
using UnityEngine.UI;

public class PlayerUi : MonoBehaviour
{
    [SerializeField]
    private Player player;

    #region Stamina
    [SerializeField]
    private Image StaminaGageUI; // スタミナゲージのUIイメージ
    private float invStaminaMax; // スタミナの最大値の逆数
    #endregion
    void Start()
    {
        // スタミナの最大値の逆数を事前計算しておく
        invStaminaMax = 1f / player.staminaMax;
    }
    void Update()
    {
        // スタミナゲージの更新
        StaminaGageUI.fillAmount = player.stamina * invStaminaMax;
    }
}
