using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

public class MainMenu : MonoBehaviour
{
    public GameObject FeedBackPanel;

    public void StartGame()
    {
        // 🔥 LOG FIREBASE EVENT: Game started via play button
        FindObjectOfType<FirebaseAnalyticsManager>()?.LogGameStarted();

        // First time? Go to Level 1, else show Level Select
        if (PlayerPrefs.GetInt("HasPlayedBefore", 0) == 0)
        {
            // 🔥 LOG FIREBASE EVENT: First time player
            FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("first_time_player", new Dictionary<string, object> {
                { "starting_level", "Levelone" },
                { "player_type", "new" },
                { "entry_point", "main_menu" }
            });

            PlayerPrefs.SetInt("HasPlayedBefore", 1);
            PlayerPrefs.SetInt("UnlockedLevel", 2); // Unlock Level 1 (build index 2) by default
            PlayerPrefs.Save();
            SceneManager.LoadScene("Levelone"); // Make sure "Levelone" is at build index 2
        }
        else
        {
            // 🔥 LOG FIREBASE EVENT: Returning player
            int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);
            int totalDiamonds = PlayerPrefs.GetInt("TotalDiamonds", 0);

            FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("returning_player", new Dictionary<string, object> {
                { "unlocked_level", unlockedLevel },
                { "total_diamonds", totalDiamonds },
                { "player_type", "returning" },
                { "entry_point", "level_select" }
            });

            SceneManager.LoadScene("LevelScreen");
        }
    }

    public void QuitGame()
    {
        // 🔥 LOG FIREBASE EVENT: Game quit from main menu
        FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("game_quit", new Dictionary<string, object> {
            { "quit_from", "main_menu" },
            { "session_duration", Time.time },
            { "total_diamonds", PlayerPrefs.GetInt("TotalDiamonds", 0) },
            { "unlocked_level", PlayerPrefs.GetInt("UnlockedLevel", 2) }
        });

        Debug.Log("Game Quit");
        Application.Quit();
    }

    public void FeedBackbutton()
    {
        // 🔥 LOG FIREBASE EVENT: Feedback panel opened
        FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("feedback_panel_opened", new Dictionary<string, object> {
            { "source", "main_menu" },
            { "open_time", Time.time }
        });

        FeedBackPanel.SetActive(true);
    }

    public void FeedBackCrossButton()
    {
        // 🔥 LOG FIREBASE EVENT: Feedback panel closed
        FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("feedback_panel_closed", new Dictionary<string, object> {
            { "source", "cross_button" },
            { "close_time", Time.time }
        });

        FeedBackPanel.SetActive(false);
    }

    // 🔥 BONUS: Log when main menu is loaded
    void Start()
    {
        FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("main_menu_loaded", new Dictionary<string, object> {
            { "total_diamonds", PlayerPrefs.GetInt("TotalDiamonds", 0) },
            { "unlocked_level", PlayerPrefs.GetInt("UnlockedLevel", 2) },
            { "has_played_before", PlayerPrefs.GetInt("HasPlayedBefore", 0) == 1 },
            { "load_time", Time.time }
        });
    }
}