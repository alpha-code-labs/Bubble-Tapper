using UnityEngine;
using UnityEngine.UI;

public class SoundToggle : MonoBehaviour
{
    [Header("Button Images")]
    public Sprite soundOnSprite;  // Drag your "sound on" image here
    public Sprite soundOffSprite; // Drag your "sound off" image here

    private Image buttonImage;
    private Button button;
    private bool isSoundOn = true;

    void Start()
    {
        // Get components
        buttonImage = GetComponent<Image>();
        button = GetComponent<Button>();

        // Add click listener
        button.onClick.AddListener(ToggleSound);

        // Load saved state
        LoadSoundState();

        // Set initial image
        UpdateButtonImage();
    }

    public void ToggleSound()
    {
        // Toggle sound state
        isSoundOn = !isSoundOn;

        // Control your SoundManager
        if (SoundManager.instance != null)
        {
            if (isSoundOn)
            {
                SoundManager.instance.SetVolume(0.5f); // Turn sound ON
                Debug.Log("Sound ON");
            }
            else
            {
                SoundManager.instance.SetVolume(0f); // Turn sound OFF (mute)
                Debug.Log("Sound OFF");
            }
        }

        // Update button image
        UpdateButtonImage();

        // Save state
        SaveSoundState();
    }

    void UpdateButtonImage()
    {
        if (buttonImage != null)
        {
            buttonImage.sprite = isSoundOn ? soundOnSprite : soundOffSprite;
        }
    }

    void SaveSoundState()
    {
        PlayerPrefs.SetInt("SoundOn", isSoundOn ? 1 : 0);
    }

    void LoadSoundState()
    {
        isSoundOn = PlayerPrefs.GetInt("SoundOn", 1) == 1; // Default to ON

        // Apply to SoundManager
        if (SoundManager.instance != null)
        {
            SoundManager.instance.SetVolume(isSoundOn ? 0.5f : 0f);
        }
    }
}