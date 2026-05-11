using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;
using UnityEngine.UI;
using DG.Tweening;

public class GameLoader : MonoBehaviour
{
    public static GameLoader instance { get; private set; }

    [SerializeField] private string m_startSceneName = "StartScene";
    [SerializeField] private string m_gameSceneName = "InGameScene";

    [Header("Transitions")] [SerializeField]
    private Image m_blackScreen; // 拖拽获取黑幕

    [SerializeField] private float m_fadeDuration = 0.5f;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        instance = this;

        // 确保黑幕初始状态
        if (m_blackScreen != null)
        {
            m_blackScreen.color = new Color(0, 0, 0, 0);
            m_blackScreen.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        LoadStartScene().Forget();
    }


    private async UniTask LoadScene(string sceneName)
    {
        await FadeIn();
        await SceneManager.LoadSceneAsync(sceneName).ToUniTask();
        await FadeOut();
    }

    public async UniTask LoadStartScene() => await LoadScene(m_startSceneName);
    public async UniTask LoadGameScene() => await LoadScene(m_gameSceneName);
    

    private async UniTask FadeIn()
    {
        if (m_blackScreen == null) return;

        m_blackScreen.gameObject.SetActive(true);
        await m_blackScreen.DOFade(1f, m_fadeDuration).SetEase(Ease.Linear).ToUniTask();
    }

    private async UniTask FadeOut()
    {
        if (m_blackScreen == null) return;

        await m_blackScreen.DOFade(0f, m_fadeDuration).SetEase(Ease.Linear).ToUniTask();
        m_blackScreen.gameObject.SetActive(false);
    }
}