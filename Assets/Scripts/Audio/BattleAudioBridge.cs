using UnityEngine;

[DisallowMultipleComponent]
public class BattleAudioBridge : MonoBehaviour
{
    public static BattleAudioBridge Instance { get; private set; }

    [SerializeField] private AudioSource m_audioSource;
    [SerializeField] private AudioClip m_attackClip;
    [SerializeField] private AudioClip m_hitClip;
    [SerializeField] private AudioClip m_winClip;
    [SerializeField] private AudioClip m_loseClip;
    [SerializeField, Range(0f, 1f)] private float m_sfxVolume = 1f;
    [SerializeField] private bool m_sfxEnabled = true;

    private void Awake()
    {
        Instance = this;

        if (!m_audioSource)
        {
            m_audioSource = GetComponent<AudioSource>();
        }
    }

    public void PlayAttack()
    {
        PlayerMoveSfxBridge.NotifyGameplayActivity();
        PlayOneShot(m_attackClip);
    }

    public void PlayHit()
    {
        PlayerMoveSfxBridge.NotifyGameplayActivity();
        PlayOneShot(m_hitClip);
    }

    public void PlayWin()
    {
        PlayerMoveSfxBridge.NotifyGameplayActivity();
        PlayOneShot(m_winClip);
    }

    public void PlayLose()
    {
        PlayerMoveSfxBridge.NotifyGameplayActivity();
        PlayOneShot(m_loseClip);
    }

    public void SetSfxVolume(float value)
    {
        m_sfxVolume = Mathf.Clamp01(value);
    }

    public void SetSfxEnabled(bool enabled)
    {
        m_sfxEnabled = enabled;
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (!m_audioSource || !clip || !m_sfxEnabled)
        {
            return;
        }

        m_audioSource.PlayOneShot(clip, m_sfxVolume);
    }
}
