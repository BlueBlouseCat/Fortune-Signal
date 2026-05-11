using System;
using System.Collections.Generic;
using UnityEngine;

namespace Player
{
    public enum PlayerAttributeType
    {
        Hp,
        San,
        Stamina,
        StaminaMax,
        SanMax,
        Attack,
        Defense,
        Wealth,
    }

    [Serializable]
    public struct PlayerAttributeDelta
    {
        public PlayerAttributeType attributeType;
        public int delta;
        [SerializeField] private string[] m_grantTag;
        public string[] grantTag => m_grantTag;

        [SerializeField] private string[] m_blockTag;
        public string[] blockTag => m_blockTag;
    }


    public class PlayerState : MonoBehaviour
    {
        [Header("Stamina")] [SerializeField, Min(1)]
        private int m_maxStamina = 6;

        [SerializeField, Min(0)] private int m_currentStamina = 6;

        [Header("Core Attributes")] [SerializeField, Min(1)]
        private int m_maxHp = 100;

        [SerializeField, Min(0)] private float m_currentHp = 100;
        [SerializeField, Min(1)] private int m_maxSan = 100;
        [SerializeField, Min(0)] private int m_currentSan = 100;

        [SerializeField] private int m_attack = 0;
        [SerializeField] private int m_defense = 0;

        private HashSet<string> m_tags = new HashSet<string>();

        public event Action<int, int> OnStaminaChanged;
        public event Action<float, int> OnHpChanged;
        public event Action<int, int> OnSanChanged;
        public event Action<int> OnWealthChanged;
        public int CurrentStamina => m_currentStamina;
        public int MaxStamina => m_maxStamina;
        public float CurrentHp => m_currentHp;
        public int MaxHp => m_maxHp;
        public int CurrentSan => m_currentSan;
        public int MaxSan => m_maxSan;

        public int Attack => m_attack;
        public int Defense => m_defense;

        private int m_wealth = 0;
        public int Wealth => m_wealth;

        [SerializeField] private int m_sanCostPerTurn = 10;

        private void Awake()
        {
            m_currentStamina = Mathf.Clamp(m_currentStamina, 0, m_maxStamina);
            m_currentHp = Mathf.Clamp(m_currentHp, 0, m_maxHp);
            m_currentSan = Mathf.Clamp(m_currentSan, 0, m_maxSan);
        }

        public void RecoverStamina(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            SetCurrentStamina(m_currentStamina + amount);
        }

        public void ApplyAttributeDelta(PlayerAttributeDelta delta)
        {
            // 作用前如果发现blockTag在玩家身上有不应用变化
            if (delta.blockTag != null && delta.blockTag.Length > 0)
            {
                foreach (var tag in delta.blockTag)
                {
                    if (m_tags.Contains(tag))
                    {
                        return;
                    }
                }
            }

            switch (delta.attributeType)
            {
                case PlayerAttributeType.Hp:
                    SetCurrentHp(m_currentHp + delta.delta);
                    break;
                case PlayerAttributeType.San:
                    SetCurrentSan(m_currentSan + delta.delta);
                    break;
                case PlayerAttributeType.Stamina:
                    SetCurrentStamina(m_currentStamina + delta.delta);
                    break;
                case PlayerAttributeType.StaminaMax:
                    m_maxStamina = Mathf.Max(1, m_maxStamina + delta.delta);
                    SetCurrentStamina(m_currentStamina); // Re-clamp current
                    break;
                case PlayerAttributeType.SanMax:
                    m_maxSan = Mathf.Max(1, m_maxSan + delta.delta);
                    SetCurrentSan(m_currentSan); // Re-clamp current
                    break;
                case PlayerAttributeType.Attack:
                    m_attack += delta.delta;
                    break;
                case PlayerAttributeType.Defense:
                    m_defense += delta.delta;
                    break;
                case PlayerAttributeType.Wealth:
                    SetCurrentWealth(m_wealth + delta.delta);
                    break;
            }

            // 属性变化作用时如果又granttag要附加到玩家身上
            if (delta.grantTag != null && delta.grantTag.Length > 0)
            {
                foreach (var tag in delta.grantTag)
                {
                    m_tags.Add(tag);
                }
            }
        }

        public void SetCurrentStamina(int value)
        {
            int clamped = Mathf.Clamp(value, 0, m_maxStamina);
            if (clamped == m_currentStamina)
            {
                return;
            }

            m_currentStamina = clamped;

            Debug.Log("Current Stamina: " + m_currentStamina);

            OnStaminaChanged?.Invoke(m_currentStamina, m_maxStamina);
        }

        public void SetCurrentHp(float value)
        {
            float clamped = Mathf.Clamp(value, 0, m_maxHp);
            if (clamped == m_currentHp)
            {
                return;
            }

            m_currentHp = clamped;

            Debug.Log("Current Hp: " + m_currentHp);
            OnHpChanged?.Invoke(m_currentHp, m_maxHp);
        }

        public void SetCurrentSan(int value)
        {
            int clamped = Mathf.Clamp(value, 0, m_maxSan);
            if (clamped == m_currentSan)
            {
                return;
            }

            m_currentSan = clamped;
            OnSanChanged?.Invoke(m_currentSan, m_maxSan);
        }

        public void SetCurrentWealth(int value)
        {
            int clamped = Mathf.Max(0, value); // Assuming wealth can't be negative
            if (clamped == m_wealth)
            {
                return;
            }

            m_wealth = clamped;
            OnWealthChanged?.Invoke(m_wealth);
        }

        public void ConsumeStamina(int cost)
        {
            SetCurrentStamina(m_currentStamina - cost);
        }

        public void ConsumeSanPerTurn()
        {
            SetCurrentSan(m_currentSan - m_sanCostPerTurn);
        }

        public bool CheckPlayerAlive()
        {
            return m_currentHp > 0 && m_currentSan > 0 && m_currentStamina > 0;
        }
    }
}