using UnityEngine;

[CreateAssetMenu(fileName = "MonsterBattleConfig", menuName = "UI/ScriptableObject/Monster Battle Config")]
public class MonsterBattleConfig : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private Sprite portrait;
    [SerializeField] private int attack;
    [SerializeField] private int defense;

    public string DisplayName => displayName;
    public Sprite Portrait => portrait;
    public int Attack => attack;
    public int Defense => defense;
}
