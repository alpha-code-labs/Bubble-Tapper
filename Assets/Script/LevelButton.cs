using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelButton : MonoBehaviour
{
    public int levelNumber; // Set to the build index of the level (e.g., 2 for Levelone)

    void Start()
    {
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);
        GetComponent<Button>().interactable = levelNumber <= unlockedLevel;
    }

    public void LoadLevel()
    {
        SceneManager.LoadScene(levelNumber);
    }

    public void GoBackToHome()
    {
        SceneManager.LoadScene("MainMenu");
    }
}

