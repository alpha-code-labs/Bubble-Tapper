using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Firebase.Analytics;

public class FirebaseAnalyticsManager : MonoBehaviour
{
    public static FirebaseAnalyticsManager instance;

    void Awake()
    {
        // 🎯 SINGLETON PATTERN: Only one instance across all scenes
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("🔥 Firebase Analytics Manager created and set to DontDestroyOnLoad");
        }
        else
        {
            Debug.Log("🔥 Firebase Analytics Manager already exists, destroying duplicate");
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Initialize Firebase Analytics
        Debug.Log("🔥 Firebase Analytics Manager initialized");
    }

    /// <summary>
    /// Call this when the PLAY button is clicked to start the game
    /// </summary>
    public void LogGameStarted()
    {
        // Get current game state
        GameManager gameManager = GameManager.instance;
        int currentLevel = gameManager?.currentLevelBuildIndex ?? 1;
        int totalDiamonds = gameManager?.totalDiamonds ?? PlayerPrefs.GetInt("TotalDiamonds", 0);
        int timerCredits = gameManager?.timerCredits ?? PlayerPrefs.GetInt("TimerCredits", 0);
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);

        LogCustomEvent("game_started", new Dictionary<string, object> {
            { "level", currentLevel },
            { "mode", "normal" },
            { "total_diamonds", totalDiamonds },
            { "timer_credits", timerCredits },
            { "unlocked_level", unlockedLevel },
            { "session_start_time", System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
            { "device_type", SystemInfo.deviceType.ToString() },
            { "platform", Application.platform.ToString() }
        });

        Debug.Log($"🔥 Game started - Level: {currentLevel}, Diamonds: {totalDiamonds}");
    }

    /// <summary>
    /// Static helper method to log events from anywhere
    /// </summary>
    public static void LogEvent(string eventName, Dictionary<string, object> parameters = null)
    {
        if (instance != null)
        {
            instance.LogCustomEvent(eventName, parameters);
        }
        else
        {
            Debug.LogWarning("🔥 FirebaseAnalyticsManager instance not found!");
        }
    }

    public void LogCustomEvent(string eventName, Dictionary<string, object> parameters = null)
    {
        if (parameters != null)
        {
            List<Parameter> firebaseParams = new List<Parameter>();
            foreach (var param in parameters)
            {
                if (param.Value is int)
                    firebaseParams.Add(new Parameter(param.Key, (int)param.Value));
                else if (param.Value is long)
                    firebaseParams.Add(new Parameter(param.Key, (long)param.Value));
                else if (param.Value is float)
                    firebaseParams.Add(new Parameter(param.Key, (float)param.Value));
                else if (param.Value is double)
                    firebaseParams.Add(new Parameter(param.Key, (double)param.Value));
                else if (param.Value is string)
                    firebaseParams.Add(new Parameter(param.Key, param.Value.ToString()));
                else if (param.Value is bool)
                    firebaseParams.Add(new Parameter(param.Key, param.Value.ToString()));
            }
            FirebaseAnalytics.LogEvent(eventName, firebaseParams.ToArray());
        }
        else
        {
            FirebaseAnalytics.LogEvent(eventName);
        }
        Debug.Log($"🔥 Logged Firebase event: {eventName}");
    }

    #region LEADERBOARD EVENTS

    /// <summary>
    /// Call this when leaderboard button is clicked
    /// </summary>
    public void LogLeaderboardOpened()
    {
        GameManager gameManager = GameManager.instance;

        LogCustomEvent("leaderboard_opened", new Dictionary<string, object> {
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "total_diamonds", gameManager?.totalDiamonds ?? 0 },
            { "timer_credits", gameManager?.timerCredits ?? 0 },
            { "source", "button_click" },
            { "session_time", Time.time }
        });
    }

    /// <summary>
    /// Call this when leaderboard is closed
    /// </summary>
    public void LogLeaderboardClosed()
    {
        LogCustomEvent("leaderboard_closed", new Dictionary<string, object> {
            { "interaction_time", Time.time },
            { "source", "close_button" }
        });
    }

    /// <summary>
    /// Call this when user submits score to leaderboard
    /// </summary>
    public void LogLeaderboardScoreSubmitted()
    {
        GameManager gameManager = GameManager.instance;

        LogCustomEvent("leaderboard_score_submitted", new Dictionary<string, object> {
            { "score_diamonds", gameManager?.totalDiamonds ?? 0 },
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "timer_credits", gameManager?.timerCredits ?? 0 },
            { "submission_time", Time.time }
        });
    }

    /// <summary>
    /// Call this when user refreshes their rank
    /// </summary>
    public void LogLeaderboardRankRefreshed()
    {
        LogCustomEvent("leaderboard_rank_refreshed", new Dictionary<string, object> {
            { "refresh_time", Time.time },
            { "source", "refresh_button" }
        });
    }

    #endregion

    #region DAILY TASK EVENTS

    /// <summary>
    /// Call this when daily task panel is opened
    /// </summary>
    public void LogDailyTaskPanelOpened()
    {
        GameManager gameManager = GameManager.instance;

        // Get daily task status
        string today = System.DateTime.Today.ToString("yyyy-MM-dd");
        bool loginClaimed = PlayerPrefs.GetString("LastDailyLoginDate", "") == today;
        bool progressClaimed = PlayerPrefs.GetString("LastLevelProgressDate", "") == today;
        int levelsToday = PlayerPrefs.GetInt($"LevelsUnlockedToday_{today}", 0);

        LogCustomEvent("daily_task_panel_opened", new Dictionary<string, object> {
            { "login_task_claimed", loginClaimed },
            { "progress_task_claimed", progressClaimed },
            { "levels_unlocked_today", levelsToday },
            { "total_diamonds", gameManager?.totalDiamonds ?? 0 },
            { "timer_credits", gameManager?.timerCredits ?? 0 },
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "source", "auto_show" }
        });
    }

    /// <summary>
    /// Call this when daily login task is claimed
    /// </summary>
    public void LogDailyLoginTaskClaimed()
    {
        GameManager gameManager = GameManager.instance;

        LogCustomEvent("daily_login_task_claimed", new Dictionary<string, object> {
            { "reward_amount", 2 }, // 2 diamonds
            { "reward_type", "diamonds" },
            { "total_diamonds_after", gameManager?.totalDiamonds ?? 0 },
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "claim_time", Time.time }
        });
    }

    /// <summary>
    /// Call this when level progress task is claimed
    /// </summary>
    public void LogLevelProgressTaskClaimed()
    {
        GameManager gameManager = GameManager.instance;
        string today = System.DateTime.Today.ToString("yyyy-MM-dd");
        int levelsToday = PlayerPrefs.GetInt($"LevelsUnlockedToday_{today}", 0);

        LogCustomEvent("level_progress_task_claimed", new Dictionary<string, object> {
            { "reward_amount", 5 }, // 5 diamonds
            { "reward_type", "diamonds" },
            { "levels_unlocked_today", levelsToday },
            { "required_levels", 2 },
            { "total_diamonds_after", gameManager?.totalDiamonds ?? 0 },
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "claim_time", Time.time }
        });
    }

    /// <summary>
    /// Call this when daily task panel is closed
    /// </summary>
    public void LogDailyTaskPanelClosed()
    {
        // Get current task status
        string today = System.DateTime.Today.ToString("yyyy-MM-dd");
        bool loginClaimed = PlayerPrefs.GetString("LastDailyLoginDate", "") == today;
        bool progressClaimed = PlayerPrefs.GetString("LastLevelProgressDate", "") == today;

        LogCustomEvent("daily_task_panel_closed", new Dictionary<string, object> {
            { "login_task_claimed", loginClaimed },
            { "progress_task_claimed", progressClaimed },
            { "all_tasks_completed", loginClaimed && progressClaimed },
            { "close_time", Time.time }
        });
    }

    /// <summary>
    /// Call this when daily reward is claimed
    /// </summary>
    public void LogDailyRewardClaimed()
    {
        GameManager gameManager = GameManager.instance;

        LogCustomEvent("daily_reward_claimed", new Dictionary<string, object> {
            { "reward_amount", 10 }, // 10 diamonds
            { "reward_type", "diamonds" },
            { "total_diamonds_after", gameManager?.totalDiamonds ?? 0 },
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "claim_time", Time.time }
        });
    }

    /// <summary>
    /// Call this when daily reward panel is opened
    /// </summary>
    public void LogDailyRewardPanelOpened()
    {
        GameManager gameManager = GameManager.instance;

        LogCustomEvent("daily_reward_panel_opened", new Dictionary<string, object> {
            { "total_diamonds", gameManager?.totalDiamonds ?? 0 },
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "source", "auto_show" }
        });
    }

    #endregion

    #region FREEZE BUTTON EVENTS

    /// <summary>
    /// Call this when freeze button is used
    /// </summary>
    public void LogFreezeButtonUsed()
    {
        GameManager gameManager = GameManager.instance;

        LogCustomEvent("freeze_button_used", new Dictionary<string, object> {
            { "current_level", gameManager?.currentLevelBuildIndex ?? 0 },
            { "timer_credits_before", gameManager?.GetTimerCredits() ?? 0 },
            { "timer_credits_after", (gameManager?.GetTimerCredits() ?? 0) - 1 },
            { "usage_time", Time.time }
        });
    }

    #endregion

    #region UI INTERACTION EVENTS

    /// <summary>
    /// Call this for general UI button clicks
    /// </summary>
    public void LogUIButtonClick(string buttonName, string screenName = "")
    {
        LogCustomEvent("ui_button_clicked", new Dictionary<string, object> {
            { "button_name", buttonName },
            { "screen_name", screenName },
            { "click_time", Time.time }
        });
    }

    /// <summary>
    /// Call this when user navigates between screens
    /// </summary>
    public void LogScreenNavigation(string fromScreen, string toScreen)
    {
        LogCustomEvent("screen_navigation", new Dictionary<string, object> {
            { "from_screen", fromScreen },
            { "to_screen", toScreen },
            { "navigation_time", Time.time }
        });
    }

    #endregion
}