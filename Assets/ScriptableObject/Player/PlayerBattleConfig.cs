using UnityEngine;

[CreateAssetMenu(fileName = "PlayerBattleConfig", menuName = "UI/ScriptableObject/Player Battle Config")]
public class PlayerBattleConfig : ScriptableObject
{
    [SerializeField] private Sprite portrait;
    [SerializeField] private int attack;
    [SerializeField] private int defense;

    public Sprite Portrait => portrait;
    public int Attack => attack;
    public int Defense => defense;
}
