using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public GameObject SettingsPanel;
    public string GameSceneName = "SampleScene";

    public void OnStart() => SceneManager.LoadScene(GameSceneName);

    public void OnSettings()
    {
        if (SettingsPanel != null) SettingsPanel.SetActive(!SettingsPanel.activeSelf);
    }

    public void OnExit()
    {
        Application.Quit();
    }
}
