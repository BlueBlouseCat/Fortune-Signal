using UnityEngine;
using UnityEngine.UI;

public class SettingPanel : BasePanel<SettingPanel>
{
    [SerializeField] private Slider sliderMusic;
    [SerializeField] private Slider sliderSound;

    [SerializeField] private Toggle togMusic;
    [SerializeField] private Toggle togSound;
    [SerializeField] private Button btnClose;

    void Start()
    {
        RegisterEvents();

        HideMe();
    }

    public override void ShowMe()
    {
        InitView();
        base.ShowMe();
    }

    private void InitView()
    {
        if(AudioSettingManager.Instance == null) return;

        MusicData data = AudioSettingManager.Instance.Data;

        if (sliderMusic != null) sliderMusic.SetValueWithoutNotify(data.bkValue);
        if (sliderSound != null) sliderSound.SetValueWithoutNotify(data.soundValue);
        if (togMusic != null) togMusic.SetIsOnWithoutNotify(data.isOpenBK);
        if (togSound != null) togSound.SetIsOnWithoutNotify(data.isOpenSound);
    }

    private void RegisterEvents()
    {
        if (btnClose != null)
        {
            btnClose.onClick.AddListener(() =>
            {
                HideMe();
            });
        }

        if(sliderMusic != null)
        {
            sliderMusic.onValueChanged.AddListener((value) =>
            {
                AudioSettingManager.Instance?.SetBgmValue(value);
                BgmAudioBridge.Instance?.SetVolume(value);
            });
        }

        if(sliderSound != null)
        {
            sliderSound.onValueChanged.AddListener((value) =>
            {
                AudioSettingManager.Instance?.SetSfxValue(value);
                PlayerMoveSfxBridge.Instance?.SetSfxVolume(value);
                BattleAudioBridge.Instance?.SetSfxVolume(value);
            });
        }

        if(togMusic != null)
        {
            togMusic.onValueChanged.AddListener((isOn) =>
            {
                AudioSettingManager.Instance?.SetBgmEnabled(isOn);
                BgmAudioBridge.Instance?.SetEnabled(isOn);
            });
        }

        if (togSound != null)
        {
            togSound.onValueChanged.AddListener(isOn =>
            {
                AudioSettingManager.Instance?.SetSfxEnabled(isOn);
                PlayerMoveSfxBridge.Instance?.SetSfxEnabled(isOn);
                BattleAudioBridge.Instance?.SetSfxEnabled(isOn);
            });
        }
    }

}
