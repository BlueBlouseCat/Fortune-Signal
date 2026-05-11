using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class StartView : MonoBehaviour
    {
        [SerializeField] private Button m_btnStart;
        [SerializeField] private Button m_btnQuit;

        private void Awake()
        {
            // 绑定按钮事件
            if (m_btnStart != null) m_btnStart.onClick.AddListener(OnStartButtonClicked);
            if (m_btnQuit != null) m_btnQuit.onClick.AddListener(OnQuitButtonClicked);
        }

        private void OnStartButtonClicked()
        {
            GameLoader.instance.LoadGameScene().Forget();
        }

        private void OnQuitButtonClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}