using Cysharp.Threading.Tasks;
using Player;
using Terrain;
using Terrain.Content;
using UnityEngine;

namespace FieldEvent
{
    public class FieldEventItem : FieldEventBase
    {
        private readonly PlayerState m_playerState;
        private readonly ItemData m_itemData;

        public string Summary { get; private set; }

        public FieldEventItem(TerrainTriggerResult result)
            : base(result)
        {
            m_playerState = GameManager.instance.playerState;
            m_itemData = result.encounterData as ItemData;
            Summary = "none";
        }

        public override async UniTask Execute()
        {
            if (m_itemData == null)
            {
                Summary = "item(no-data)";
                return;
            }

            Debug.Log("Encounter Item: " + m_itemData.name + " " + m_itemData.displayName);
            
            GamePanel.Instance?.ShowEncounterIcon(m_itemData.sprite);
            await UniTask.Delay(1000);
            GamePanel.Instance?.ClearEncounterIcon();

            if (m_playerState == null)
            {
                Summary = "item(no-player-state)";
                return;
            }

            var rewards = m_itemData.encounterRewards;
            if (rewards == null || rewards.Length == 0)
            {
                Summary = string.IsNullOrWhiteSpace(m_itemData.displayName)
                    ? "item(no-reward)"
                    : m_itemData.displayName + "(no-reward)";
                return;
            }

            Summary = string.IsNullOrWhiteSpace(m_itemData.displayName) ? "item" : m_itemData.displayName;
            for (int i = 0; i < rewards.Length; i++)
            {
                PlayerAttributeDelta delta = rewards[i];
                m_playerState.ApplyAttributeDelta(delta);
                Summary += " " + ToSummaryToken(delta);
            }

            Debug.Log("[FieldEventItem] Applied via PlayerState.ApplyAttributeDelta: " + Summary);
        }

        private static string ToSummaryToken(PlayerAttributeDelta delta)
        {
            string value = delta.delta >= 0 ? "+" + delta.delta : delta.delta.ToString();
            switch (delta.attributeType)
            {
                case PlayerAttributeType.Hp:
                    return "hp" + value;
                case PlayerAttributeType.San:
                    return "san" + value;
                case PlayerAttributeType.Stamina:
                    return "stamina" + value;
                // case PlayerAttributeType.Steps:
                //     return "steps" + value;
                default:
                    return "unknown" + value;
            }
        }
    }
}