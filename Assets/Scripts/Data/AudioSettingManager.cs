using System.IO;
using UnityEngine;
using UnityEngine.Audio;

public class AudioSettingManager : MonoBehaviour
{
    private static AudioSettingManager instance;
    public static AudioSettingManager Instance => instance;

    [SerializeField] private AudioMixer audioMixer;

    private MusicData musicData;
    private string savePath;

    private const string BgmParam = "BGMVolume";
    private const string SfxParam = "SFXVolume";

    public MusicData Data => musicData;

    private void Awake()
    {
        instance = this;
        DontDestroyOnLoad(gameObject);

        savePath = Path.Combine(Application.persistentDataPath, "music_setting.json");

        LoadData();
        ApplyData();
    }

    private void LoadData()
    {
        if(File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            musicData = JsonUtility.FromJson<MusicData>(json);
        }
        else
        {
            musicData = new MusicData();
            SaveData();
        }
    }

    public void SaveData()
    {
        string json = JsonUtility.ToJson(musicData, true);
        File.WriteAllText(savePath, json);
    }

    public void SetBgmEnabled(bool enable)
    {
        musicData.isOpenBK = enable;
        ApplyBgm();
        SaveData();
    }

    public void SetSfxEnabled(bool enable)
    {
        musicData.isOpenSound = enable;
        ApplySfx();
        SaveData();
    }

    public void SetBgmValue(float value)
    {
        musicData.bkValue = Mathf.Clamp01(value);
        ApplyBgm();
        SaveData();
    }

    public void SetSfxValue(float value)
    {
        musicData.soundValue = Mathf.Clamp01(value);
        ApplySfx();
        SaveData();
    }

    private void ApplyData()
    {
        ApplyBgm();
        ApplySfx();
    }

    private void ApplyBgm()
    {
        float value = musicData.isOpenBK ? musicData.bkValue : 0.0001f;
        audioMixer.SetFloat(BgmParam, Mathf.Log10(value) * 20f);
    }

    private void ApplySfx()
    {
        float value = musicData.isOpenSound ? musicData.soundValue : 0.0001f;
        audioMixer.SetFloat(SfxParam, Mathf.Log10(value) * 20f);
    }
}
