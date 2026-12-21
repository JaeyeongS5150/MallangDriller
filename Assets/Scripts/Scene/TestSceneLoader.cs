using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary> SJY : 1차 빌드 테스트용 씬 이동 관리 </summary>
public class SceneLoader : MonoBehaviour
{
    private const string MenuSceneName = "BuildTestScene";

    /// <summary> SJY : 지정된 테스트 씬으로 이동 </summary>
    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    /// <summary> SJY : 테스트 시작 화면으로 복귀 </summary>
    public void ReturnToMenu()
    {
        LoadScene(MenuSceneName);
    }

    /// <summary> SJY : ESC 입력 시 시작 화면으로 복귀 </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (SceneManager.GetActiveScene().name != MenuSceneName)
            {
                ReturnToMenu();
            }
        }
    }

    /// <summary> SJY : 게임 종료 </summary>
    public void QuitGame()
    {
        Application.Quit();
    }
}