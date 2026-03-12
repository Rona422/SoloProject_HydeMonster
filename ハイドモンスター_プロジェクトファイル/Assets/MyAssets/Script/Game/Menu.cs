using UnityEngine;

public class Menu : SingletonMonoBehaviour<Menu>
{
    public bool openMenu = false;
    [SerializeField]
    private GameObject menuUI;
    public void OpenMenu()
    {
        menuUI.SetActive(true);
        openMenu = true;
    }
    public void CloseMenu()
    {
        menuUI.SetActive(false);
        openMenu = false;
    }
    public void ExitGame()
    {
        Application.Quit();
    }
}
