using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEditor.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class ResultView : BasePanel<ResultView>
    {
        [SerializeField] private CanvasGroup m_successPanel;
        [SerializeField] private TMP_Text m_bonusText;
        [SerializeField] private Image m_failurePanel;

        protected override void Awake()
        {
            base.Awake();
            gameObject.SetActive(false);
        }

        public async UniTask Success(int bonus)
        {
            gameObject.SetActive(true);
            m_failurePanel.gameObject.SetActive(false);
            m_successPanel.gameObject.SetActive(true);
            m_bonusText.text = bonus.ToString();
            await m_successPanel.DOFade(1, 0.5f).From(0);
        }

        public async UniTask Failure()
        {
            gameObject.SetActive(true);
            m_failurePanel.gameObject.SetActive(true);
            m_successPanel.gameObject.SetActive(false);
            await m_failurePanel.DOFade(1, 0.5f).From(0);
        }
    }
}