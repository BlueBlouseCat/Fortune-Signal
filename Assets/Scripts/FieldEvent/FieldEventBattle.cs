using System;
using Cysharp.Threading.Tasks;
using Player;
using Terrain;
using Terrain.Content;
using UnityEngine;

namespace FieldEvent.Battle
{
    public class FieldEventBattle : FieldEventBase
    {
        private PlayerState m_playerState;
        private MonsterState m_monsterState;
        private TerrainTriggerResult m_triggerResult;

        public FieldEventBattle(Terrain.TerrainTriggerResult triggerResult) : base(triggerResult)
        {
            m_triggerResult = triggerResult;
            m_playerState = GameManager.instance.playerState;
            m_monsterState = new MonsterState(triggerResult.encounterData as MonsterData);
        }

        public override async UniTask Execute()
        {
            Debug.Log("Battle Started: " + m_monsterState.displayName);
            GamePanel.Instance?.ShowEncounterIcon((m_triggerResult.encounterData as MonsterData)?.sprite);

            var fightPanel = FightPanel.Instance;
            fightPanel.SetupFight(m_playerState, m_monsterState);
            await fightPanel.WaitForFightBeginAsync();

            while (m_playerState.CurrentHp > 0 && m_monsterState.currentHp > 0)
            {
                await PlayerAttack();
                if (m_monsterState.currentHp <= 0) break;

                await EnemyAttack();
                if (m_monsterState.currentHp <= 0) break;
            }

            fightPanel.EndFight();
            GamePanel.Instance?.ClearEncounterIcon();

            if (m_playerState.CurrentHp > 0)
            {
                foreach (var encounterDataEncounterReward in m_triggerResult.encounterData.encounterRewards)
                {
                    m_playerState.ApplyAttributeDelta(encounterDataEncounterReward);
                }
            }
        }

        private async UniTask PlayerAttack()
        {
            GamePanel.Instance?.PlayAttackAsync();
            BattleAudioBridge.Instance?.PlayAttack();
            int damage = m_playerState.Attack;
            Debug.Log("Player Attack: " + damage);
            m_monsterState.SetHealth(Math.Max(0, m_monsterState.currentHp - damage));
            await UniTask.Delay(500);
        }

        private async UniTask EnemyAttack()
        {
            GamePanel.Instance?.PlayHitAsync();
            BattleAudioBridge.Instance?.PlayHit();
            float damage = m_monsterState.attack * (1 - m_playerState.Defense / 100.0f);
            Debug.Log("Enemy Attack: " + damage);
            m_playerState.SetCurrentHp(Math.Max(0, m_playerState.CurrentHp - damage));

            await UniTask.Delay(500);
        }
    }
}