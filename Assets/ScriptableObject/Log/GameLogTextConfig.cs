using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Config/Game Log Text Config")]
public class GameLogTextConfig : ScriptableObject
{
    [TextArea(2, 4)]
    [SerializeField] private List<string> lines = new();

    [SerializeField] private bool randomPick = true;
    [SerializeField] private bool noRepeatUntilCycle = true;

    private int _index = 0;
    private List<int> _randomOrder = new();

    public string GetNext()
    {
        if (lines == null || lines.Count == 0)
        {
            return string.Empty;
        }

        if (!randomPick)
        {
            string value = lines[_index];
            _index = (_index + 1) % lines.Count;
            return value;
        }

        if (!noRepeatUntilCycle)
        {
            int randomIndex = Random.Range(0, lines.Count);
            return lines[randomIndex];
        }

        if (_randomOrder.Count == 0)
        {
            _randomOrder = new List<int>();
            for (int i = 0; i < lines.Count; i++)
            {
                _randomOrder.Add(i);
            }

            for (int i = 0; i < _randomOrder.Count; i++)
            {
                int swap = Random.Range(i, _randomOrder.Count);
                (_randomOrder[i], _randomOrder[swap]) = (_randomOrder[swap], _randomOrder[i]);
            }
        }

        int index = _randomOrder[0];
        _randomOrder.RemoveAt(0);
        return lines[index];
    }
}
