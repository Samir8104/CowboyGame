using UnityEngine;
using UnityEngine.SceneManagement;

public class menuController : MonoBehaviour
{
    public GameObject LevelMenu;
    public GameObject CreditsMenu;
    //public GameObject CreditsMenu;

    public void onStartClick()
    {
        resetAllMenus();
        LevelMenu.SetActive(true);
    }
    public void onCreditsClick()
    {
        resetAllMenus();
        CreditsMenu.SetActive(true);
    }

    public void onLevelOneClick()
    {
        SceneManager.LoadScene("LevelOne");
    }

    public void onLevelTwoClick()
    {
        SceneManager.LoadScene("LevelTwo");
    }

    public void onQuitClick()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private void resetAllMenus() // only 2 menus but hey if it works it works
    {
        LevelMenu.SetActive(false);
        CreditsMenu.SetActive(false);
    }
}
