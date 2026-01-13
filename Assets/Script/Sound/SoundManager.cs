using UnityEngine;
using System.Collections;

public class SoundManager : MonoBehaviour
{
    [Header("Background Music")]
    public AudioClip musicClip;

    [Header("Settings")]
    [Range(0f, 1f)]
    public float volume = 0.5f;
    public bool playOnStart = true;
    public bool loop = true;
    public bool persistBetweenScenes = true;

    [Header("Fade Settings")]
    public bool useFadeTransition = true;
    public float fadeInDuration = 2f;
    public float fadeOutDuration = 1.5f;
    public float crossfadeDuration = 1f; // Duration for seamless loop crossfade

    private AudioSource audioSource;
    private AudioSource secondaryAudioSource; // For seamless looping
    public static SoundManager instance;

    private float targetVolume;
    private bool isCurrentlyFading = false;

    void Awake()
    {
        // Make sure only one background music exists
        if (instance == null)
        {
            instance = this;
            if (persistBetweenScenes)
            {
                DontDestroyOnLoad(gameObject);
            }
            SetupAudioSources();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (playOnStart && musicClip != null)
        {
            if (useFadeTransition)
                PlayMusicWithFade();
            else
                PlayMusic();
        }
    }

    void SetupAudioSources()
    {
        // Primary audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // Secondary audio source for seamless looping
        secondaryAudioSource = gameObject.AddComponent<AudioSource>();

        // Configure both sources
        SetupAudioSource(audioSource);
        SetupAudioSource(secondaryAudioSource);

        targetVolume = volume;

        if (useFadeTransition && loop)
        {
            // For seamless looping, disable built-in loop and handle manually
            audioSource.loop = false;
            secondaryAudioSource.loop = false;
        }
    }

    void SetupAudioSource(AudioSource source)
    {
        source.clip = musicClip;
        source.volume = useFadeTransition ? 0f : volume; // Start at 0 if using fade
        source.loop = loop && !useFadeTransition; // Only use built-in loop if not using fade
        source.playOnAwake = false;
    }

    void Update()
    {
        // Handle seamless looping with crossfade
        if (useFadeTransition && loop && musicClip != null)
        {
            HandleSeamlessLoop();
        }
    }

    void HandleSeamlessLoop()
    {
        // Check if primary source is near the end
        if (audioSource.isPlaying && !isCurrentlyFading)
        {
            float timeRemaining = musicClip.length - audioSource.time;

            if (timeRemaining <= crossfadeDuration && timeRemaining > 0)
            {
                StartCoroutine(CrossfadeLoop());
            }
        }

        // Check if secondary source is near the end
        if (secondaryAudioSource.isPlaying && !isCurrentlyFading)
        {
            float timeRemaining = musicClip.length - secondaryAudioSource.time;

            if (timeRemaining <= crossfadeDuration && timeRemaining > 0)
            {
                StartCoroutine(CrossfadeLoop(true));
            }
        }
    }

    IEnumerator CrossfadeLoop(bool useSecondaryAsSource = false)
    {
        isCurrentlyFading = true;

        AudioSource sourceToFadeOut = useSecondaryAsSource ? secondaryAudioSource : audioSource;
        AudioSource sourceToFadeIn = useSecondaryAsSource ? audioSource : secondaryAudioSource;

        // Start the new track
        sourceToFadeIn.time = 0f;
        sourceToFadeIn.volume = 0f;
        sourceToFadeIn.Play();

        // Crossfade
        float elapsed = 0f;
        float startVolumeOut = sourceToFadeOut.volume;

        while (elapsed < crossfadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / crossfadeDuration;

            sourceToFadeOut.volume = Mathf.Lerp(startVolumeOut, 0f, t);
            sourceToFadeIn.volume = Mathf.Lerp(0f, targetVolume, t);

            yield return null;
        }

        // Ensure final values
        sourceToFadeOut.volume = 0f;
        sourceToFadeIn.volume = targetVolume;
        sourceToFadeOut.Stop();

        isCurrentlyFading = false;

        Debug.Log("🎵 Seamless loop crossfade completed");
    }

    public void PlayMusic()
    {
        if (musicClip != null && audioSource != null)
        {
            audioSource.volume = volume;
            audioSource.Play();
            Debug.Log("🎵 Background music started playing");
        }
    }

    public void PlayMusicWithFade()
    {
        if (musicClip != null && audioSource != null)
        {
            StopAllCoroutines();
            StartCoroutine(FadeInMusic());
        }
    }

    IEnumerator FadeInMusic()
    {
        audioSource.volume = 0f;
        audioSource.Play();

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(0f, targetVolume, elapsed / fadeInDuration);
            yield return null;
        }

        audioSource.volume = targetVolume;
        Debug.Log("🎵 Background music faded in");
    }

    public void StopMusic()
    {
        if (useFadeTransition)
        {
            StopMusicWithFade();
        }
        else
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            if (secondaryAudioSource != null && secondaryAudioSource.isPlaying)
            {
                secondaryAudioSource.Stop();
            }
        }
    }

    public void StopMusicWithFade()
    {
        StopAllCoroutines();
        StartCoroutine(FadeOutMusic());
    }

    IEnumerator FadeOutMusic()
    {
        float startVolume = audioSource.volume;
        float startVolumeSecondary = secondaryAudioSource.volume;

        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeOutDuration;

            audioSource.volume = Mathf.Lerp(startVolume, 0f, t);
            secondaryAudioSource.volume = Mathf.Lerp(startVolumeSecondary, 0f, t);

            yield return null;
        }

        audioSource.volume = 0f;
        secondaryAudioSource.volume = 0f;
        audioSource.Stop();
        secondaryAudioSource.Stop();

        Debug.Log("🎵 Background music faded out");
    }

    public void PauseMusic()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Pause();
        }
        if (secondaryAudioSource != null && secondaryAudioSource.isPlaying)
        {
            secondaryAudioSource.Pause();
        }
    }

    public void ResumeMusic()
    {
        if (audioSource != null)
        {
            audioSource.UnPause();
        }
        if (secondaryAudioSource != null)
        {
            secondaryAudioSource.UnPause();
        }
    }

    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);
        targetVolume = volume;

        if (audioSource != null && !isCurrentlyFading)
        {
            audioSource.volume = volume;
        }
        if (secondaryAudioSource != null && !isCurrentlyFading)
        {
            secondaryAudioSource.volume = volume;
        }
    }

    // New method to change music with crossfade
    public void ChangeMusicWithFade(AudioClip newClip)
    {
        if (newClip == null) return;

        StopAllCoroutines();
        StartCoroutine(ChangeMusicCoroutine(newClip));
    }

    IEnumerator ChangeMusicCoroutine(AudioClip newClip)
    {
        // Fade out current music
        if (audioSource.isPlaying)
        {
            float elapsed = 0f;
            float startVolume = audioSource.volume;

            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                audioSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeOutDuration);
                yield return null;
            }

            audioSource.Stop();
        }

        // Change clip and fade in
        musicClip = newClip;
        audioSource.clip = newClip;
        secondaryAudioSource.clip = newClip;

        yield return StartCoroutine(FadeInMusic());
    }

    // Static methods for easy access
    public static void Play()
    {
        if (instance != null)
        {
            if (instance.useFadeTransition)
                instance.PlayMusicWithFade();
            else
                instance.PlayMusic();
        }
    }

    public static void Stop()
    {
        if (instance != null)
        {
            instance.StopMusic();
        }
    }

    public static void Pause()
    {
        if (instance != null)
        {
            instance.PauseMusic();
        }
    }

    public static void Resume()
    {
        if (instance != null)
        {
            instance.ResumeMusic();
        }
    }

    public static void ChangeMusic(AudioClip newClip)
    {
        if (instance != null)
        {
            instance.ChangeMusicWithFade(newClip);
        }
    }

    public static void SetMasterVolume(float newVolume)
    {
        if (instance != null)
        {
            instance.SetVolume(newVolume);
        }
    }
}