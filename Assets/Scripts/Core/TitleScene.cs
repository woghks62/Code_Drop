using UnityEngine;

public class TitleScene : MonoBehaviour
{
    [SerializeField] private GameObject _settingPanel;
    
    private void Start()
    {
        _settingPanel.SetActive(false);
        SoundManager.Instance?.BGMPlay(BGMType.Title);
    }

    public void GameStartButton()
    {
        GameManager.Instance.LoadOutScene();
    }

    public void SettingButton()
    {
        _settingPanel.SetActive(true);
    }

    public void SettingBackButton()
    {
        _settingPanel.SetActive(false);
    }
    
    public void QuitButton()
    {
        GameManager.Instance.QuitGame();
    }
}
