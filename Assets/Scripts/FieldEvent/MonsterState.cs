using System;
using Terrain.Content;
using UnityEngine;

namespace FieldEvent.Battle
{
    public class MonsterState
    {
        public event Action<int> OnHealthChanged;
        
        public string displayName { get; private set; }
        public int currentHp { get; private set; }
        public int attack { get; private set; }

        public MonsterState(MonsterData monsterData)
        {
            currentHp = monsterData.health;
            attack = monsterData.attack;
            displayName = monsterData.name;
        }

        public void SetHealth(int value)
        {
            currentHp = value;
            OnHealthChanged?.Invoke(currentHp);
        }
    }
}