using Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class SignalStrengthView : MonoBehaviour
    {
        [SerializeField] private Image[] m_signalCells;
        [SerializeField] private TMP_Text m_wealthText;

        private SignalReceiver m_signalReceiver;
        private PlayerState m_playerState;

        private void Start()
        {
            m_signalReceiver = GameManager.instance.signalReceiver;
            m_signalReceiver.OnSignalStrengthChanged += HandleSignalStrengthChanged;

            m_playerState = GameManager.instance.playerState;
            m_playerState.OnWealthChanged += HandleWealthChanged;
            SetSignalStrength(0);
        }

        private void HandleWealthChanged(int value)
        {
            SetWealthText(value);
        }

        private void OnDestroy()
        {
            m_signalReceiver.OnSignalStrengthChanged -= HandleSignalStrengthChanged;
            m_playerState.OnWealthChanged -= HandleWealthChanged;
        }

        private void HandleSignalStrengthChanged(int strength)
        {
            SetSignalStrength(strength);
        }

        void SetSignalStrength(int strength)
        {
            for (var i = 0; i < m_signalCells.Length; i++)
            {
                m_signalCells[i].enabled = i < strength;
            }
        }

        void SetWealthText(int wealth)
        {
            m_wealthText.text = wealth.ToString();
        }
    }
}