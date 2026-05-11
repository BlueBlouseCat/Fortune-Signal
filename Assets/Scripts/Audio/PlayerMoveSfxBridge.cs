using Controller;
using FieldEvent;
using Player;
using Terrain;
using UnityEngine;

public enum AudioPlayMode
{
    Normal,
    Mix,
    InterruptAndPlayNext,
}

[DisallowMultipleComponent]
public class PlayerMoveSfxBridge : MonoBehaviour
{
    public static PlayerMoveSfxBridge Instance { get; private set; }

    [Header("Bindings")]
    [SerializeField] private PlayerMovement m_playerMovement;
    [SerializeField] private PlayerState m_playerState;
    [SerializeField] private TerrainTraversalDataManager m_traversalDataManager;
    [SerializeField] private AudioSource m_audioSource;

    [Header("Clips")]
    [SerializeField] private AudioClip m_stepClip;
    [SerializeField] private AudioClip m_pickupClip;
    [SerializeField] private AudioClip m_lowStatusClip;

    [Header("Playback")]
    [SerializeField, Min(0f)] private float m_minStepInterval = 0.08f;
    [SerializeField] private Vector2 m_pitchRange = new Vector2(0.96f, 1.04f);
    [SerializeField] private Vector2 m_volumeRange = new Vector2(0.92f, 1f);
    [SerializeField] private AudioPlayMode m_playMode = AudioPlayMode.Mix;
    [SerializeField, Range(0f, 1f)] private float m_sfxVolume = 1f;
    [SerializeField] private bool m_sfxEnabled = true;
    [SerializeField, Range(0f, 1f)] private float m_lowHpThreshold = 0.3f;
    [SerializeField, Range(0f, 1f)] private float m_lowStaminaThreshold = 0.3f;
    [SerializeField, Min(0f)] private float m_lowStatusIdleDelay = 1f;
    [SerializeField, Min(0f)] private float m_lowStatusRepeatInterval = 3f;

    private bool m_isMoveSubscribed;
    private bool m_isStepRecordedSubscribed;
    private float m_lastPlayTime = -999f;
    private float m_lastLowStatusPlayTime = -999f;
    private static float s_lastGameplayActivityTime = -999f;

    private void Awake()
    {
        Instance = this;
        ResolveReferences();
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void Start()
    {
        if (!IsFullySubscribed())
        {
            TrySubscribe();
        }
    }

    private void Update()
    {
        if (!IsFullySubscribed())
        {
            TrySubscribe();
        }

        TryPlayLowStatusSfx();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetSfxVolume(float value)
    {
        m_sfxVolume = Mathf.Clamp01(value);
    }

    public void SetSfxEnabled(bool enabled)
    {
        m_sfxEnabled = enabled;
    }

    private bool IsFullySubscribed()
    {
        return m_isMoveSubscribed && m_isStepRecordedSubscribed;
    }

    private void ResolveReferences()
    {
        if (!m_audioSource)
        {
            m_audioSource = GetComponent<AudioSource>();
        }

        if (!m_playerMovement)
        {
            if (GameManager.instance && GameManager.instance.playerMovement)
            {
                m_playerMovement = GameManager.instance.playerMovement;
            }
            else
            {
                m_playerMovement = FindObjectOfType<PlayerMovement>();
            }
        }

        if (!m_playerState)
        {
            if (GameManager.instance && GameManager.instance.playerState)
            {
                m_playerState = GameManager.instance.playerState;
            }
            else
            {
                m_playerState = FindObjectOfType<PlayerState>();
            }
        }

        if (!m_traversalDataManager)
        {
            if (m_playerMovement)
            {
                m_traversalDataManager = m_playerMovement.GetComponent<TerrainTraversalDataManager>();
            }

            if (!m_traversalDataManager)
            {
                m_traversalDataManager = FindObjectOfType<TerrainTraversalDataManager>();
            }
        }
    }

    private void TrySubscribe()
    {
        ResolveReferences();

        if (!m_isMoveSubscribed && m_playerMovement)
        {
            m_playerMovement.OnPlayerMove += HandlePlayerMove;
            m_isMoveSubscribed = true;
        }

        if (!m_isStepRecordedSubscribed && m_traversalDataManager)
        {
            m_traversalDataManager.OnStepRecorded += HandleStepRecorded;
            m_isStepRecordedSubscribed = true;
        }
    }

    private void Unsubscribe()
    {
        if (m_isMoveSubscribed && m_playerMovement)
        {
            m_playerMovement.OnPlayerMove -= HandlePlayerMove;
        }

        if (m_isStepRecordedSubscribed && m_traversalDataManager)
        {
            m_traversalDataManager.OnStepRecorded -= HandleStepRecorded;
        }

        m_isMoveSubscribed = false;
        m_isStepRecordedSubscribed = false;
    }

    private void HandlePlayerMove(Vector3Int _)
    {
        NotifyGameplayActivity();

        if (Time.time - m_lastPlayTime < m_minStepInterval)
        {
            return;
        }

        m_lastPlayTime = Time.time;
        PlayClip(m_stepClip);
    }

    private void HandleStepRecorded(TerrainTriggerResult result, Vector3Int _)
    {
        if (result.eventType != TerrainEventType.Item)
        {
            return;
        }

        NotifyGameplayActivity();
        PlayClip(m_pickupClip);
    }

    private void TryPlayLowStatusSfx()
    {
        if (!m_playerState || !m_lowStatusClip)
        {
            return;
        }

        if (!HasLowStatus())
        {
            return;
        }

        if (Time.time - s_lastGameplayActivityTime < m_lowStatusIdleDelay)
        {
            return;
        }

        if (Time.time - m_lastLowStatusPlayTime < m_lowStatusRepeatInterval)
        {
            return;
        }

        m_lastLowStatusPlayTime = Time.time;
        PlayClip(m_lowStatusClip);
    }

    private bool HasLowStatus()
    {
        bool lowHp = m_playerState.CurrentHp <= m_playerState.MaxHp * m_lowHpThreshold;
        bool lowStamina = m_playerState.CurrentStamina <= m_playerState.MaxStamina * m_lowStaminaThreshold;
        return lowHp || lowStamina;
    }

    public static void NotifyGameplayActivity()
    {
        s_lastGameplayActivityTime = Time.time;
    }

    private void PlayClip(AudioClip clip)
    {
        if (!m_audioSource || !clip || !m_sfxEnabled)
        {
            return;
        }

        NotifyGameplayActivity();

        float pitch = Random.Range(Mathf.Min(m_pitchRange.x, m_pitchRange.y), Mathf.Max(m_pitchRange.x, m_pitchRange.y));
        float volumeScale = Random.Range(Mathf.Min(m_volumeRange.x, m_volumeRange.y), Mathf.Max(m_volumeRange.x, m_volumeRange.y)) * m_sfxVolume;

        if (m_playMode == AudioPlayMode.Mix)
        {
            m_audioSource.pitch = pitch;
            m_audioSource.PlayOneShot(clip, volumeScale);
            return;
        }

        if (m_playMode == AudioPlayMode.InterruptAndPlayNext)
        {
            m_audioSource.Stop();
            m_audioSource.clip = clip;
            m_audioSource.pitch = pitch;
            m_audioSource.volume = volumeScale;
            m_audioSource.Play();
            return;
        }

        if (m_audioSource.isPlaying)
        {
            return;
        }

        m_audioSource.clip = clip;
        m_audioSource.pitch = pitch;
        m_audioSource.volume = volumeScale;
        m_audioSource.Play();
    }
}
