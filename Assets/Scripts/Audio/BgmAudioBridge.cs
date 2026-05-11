using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum BgmPlayMode
{
    ListLoop,
    Random,
    SingleLoop,
}

[DisallowMultipleComponent]
public class BgmAudioBridge : MonoBehaviour
{
    public static BgmAudioBridge Instance { get; private set; }

    [Header("Bindings")]
    [SerializeField] private AudioSource m_audioSource;

    [Header("Playlist")]
    [SerializeField] private List<AudioClip> m_playlist = new List<AudioClip>();
    [SerializeField] private BgmPlayMode m_playMode = BgmPlayMode.ListLoop;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float m_volume = 1f;
    [SerializeField] private bool m_enabled = true;

    [Header("Scene Trigger")]
    [SerializeField] private bool m_playOnAnyNonBootstrapScene = true;
    [SerializeField] private string m_bootstrapSceneName = "GameEntry";
    [SerializeField] private List<string> m_levelSceneNames = new List<string>();

    private int m_currentIndex = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (!m_audioSource)
        {
            m_audioSource = GetComponent<AudioSource>();
        }

        ApplyVolume();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Update()
    {
        if (!m_audioSource || m_playlist.Count == 0)
        {
            return;
        }

        // Non-loop modes rely on this to schedule the next track.
        if (!m_audioSource.isPlaying)
        {
            PlayNextByMode();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!ShouldPlayForScene(scene.name))
        {
            return;
        }

        PlayFromStart();
    }

    private bool ShouldPlayForScene(string sceneName)
    {
        if (m_playOnAnyNonBootstrapScene)
        {
            return !string.IsNullOrEmpty(sceneName) && sceneName != m_bootstrapSceneName;
        }

        return m_levelSceneNames != null && m_levelSceneNames.Contains(sceneName);
    }

    public void SetPlayMode(BgmPlayMode playMode)
    {
        m_playMode = playMode;
    }

    public void SetVolume(float value)
    {
        m_volume = Mathf.Clamp01(value);
        ApplyVolume();
    }

    public void SetEnabled(bool enabled)
    {
        m_enabled = enabled;
        ApplyVolume();
    }

    public void AddBgm(AudioClip clip)
    {
        if (!clip)
        {
            return;
        }

        m_playlist.Add(clip);
    }

    public bool RemoveBgm(AudioClip clip)
    {
        if (!clip)
        {
            return false;
        }

        return m_playlist.Remove(clip);
    }

    public bool RemoveAt(int index)
    {
        if (index < 0 || index >= m_playlist.Count)
        {
            return false;
        }

        m_playlist.RemoveAt(index);
        if (m_currentIndex >= m_playlist.Count)
        {
            m_currentIndex = m_playlist.Count - 1;
        }
        return true;
    }

    public void ClearPlaylist()
    {
        m_playlist.Clear();
        m_currentIndex = -1;
        if (m_audioSource)
        {
            m_audioSource.Stop();
            m_audioSource.clip = null;
        }
    }

    public void PlayFromStart()
    {
        if (!m_audioSource || m_playlist.Count == 0)
        {
            return;
        }

        if (m_playMode == BgmPlayMode.SingleLoop)
        {
            if (m_currentIndex < 0 || m_currentIndex >= m_playlist.Count)
            {
                m_currentIndex = 0;
            }
            PlayIndex(m_currentIndex, true);
            return;
        }

        if (m_playMode == BgmPlayMode.Random)
        {
            PlayRandom(false);
            return;
        }

        m_currentIndex = 0;
        PlayIndex(m_currentIndex, false);
    }

    public void PlayNextByMode()
    {
        if (!m_audioSource || m_playlist.Count == 0)
        {
            return;
        }

        if (m_playMode == BgmPlayMode.SingleLoop)
        {
            if (m_currentIndex < 0 || m_currentIndex >= m_playlist.Count)
            {
                m_currentIndex = 0;
            }
            PlayIndex(m_currentIndex, true);
            return;
        }

        if (m_playMode == BgmPlayMode.Random)
        {
            PlayRandom(false);
            return;
        }

        m_currentIndex = (m_currentIndex + 1 + m_playlist.Count) % m_playlist.Count;
        PlayIndex(m_currentIndex, false);
    }

    public void StopBgm()
    {
        if (!m_audioSource)
        {
            return;
        }

        m_audioSource.Stop();
    }

    private void PlayRandom(bool loop)
    {
        if (m_playlist.Count == 0)
        {
            return;
        }

        int next = Random.Range(0, m_playlist.Count);
        m_currentIndex = next;
        PlayIndex(next, loop);
    }

    private void PlayIndex(int index, bool loop)
    {
        if (!m_audioSource || index < 0 || index >= m_playlist.Count)
        {
            return;
        }

        AudioClip clip = m_playlist[index];
        if (!clip)
        {
            return;
        }

        m_audioSource.loop = loop;
        m_audioSource.clip = clip;
        ApplyVolume();
        m_audioSource.Play();
    }

    private void ApplyVolume()
    {
        if (!m_audioSource)
        {
            return;
        }

        m_audioSource.volume = m_enabled ? m_volume : 0f;
    }
}
