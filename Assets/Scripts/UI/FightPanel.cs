using UnityEngine;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using FieldEvent.Battle;
using Player;
using TMPro;
using DG.Tweening;

public class FightPanel : BasePanel<FightPanel>
{
    [SerializeField] private Image texPlayer;
    [SerializeField] private Image texMonster;
    [SerializeField] private TMP_Text labPlayerATK;
    [SerializeField] private TMP_Text labPlayerDEF;
    [SerializeField] private TMP_Text labMonsterATK;
    [SerializeField] private TMP_Text labMonsterHP;
    [SerializeField] private TMP_Text labMonsterName;
    [SerializeField] private Button BtnEngage;
    private UniTaskCompletionSource _fightBeginTcs;

    private MonsterState m_monsterState;

    // 动画相关
    [SerializeField] private RectTransform panelAnimRoot;
    [SerializeField] private float showDuration = 0.25f;
    [SerializeField] private Ease showEase = Ease.OutBack;

    private Tween _showTween;


    private void Start()
    {
        if (BtnEngage != null)
        {
            BtnEngage.onClick.AddListener(HandleEngageClicked);
        }

        HideMe();

        if (panelAnimRoot != null)
        {
            panelAnimRoot.localScale = Vector3.one;
        }
    }

    public void SetupFight(PlayerState playerState, MonsterState monsterState)
    {
        if (playerState != null)
        {
            // texPlayer.sprite = playerConfig.Portrait;
            labPlayerATK.text = playerState.Attack.ToString();
            labPlayerDEF.text = playerState.Defense.ToString();
        }

        if (monsterState != null)
        {
            m_monsterState = monsterState;

            // texMonster.sprite = monsterState.Portrait;
            labMonsterATK.text = monsterState.attack.ToString();
            labMonsterName.text = monsterState.displayName;
            SetMonsterHealth(monsterState.currentHp);

            monsterState.OnHealthChanged += HandleMonsterHealthChanged;
        }
    }

    private void HandleMonsterHealthChanged(int value)
    {
        SetMonsterHealth(value);
    }

    public void EndFight()
    {
        HideMe();
        m_monsterState.OnHealthChanged -= HandleMonsterHealthChanged;
    }

    void SetMonsterHealth(int value)
    {
        labMonsterHP.text = value.ToString();
    }

    public UniTask WaitForFightBeginAsync()
    {
        ShowMe();
        _fightBeginTcs = new UniTaskCompletionSource();
        return _fightBeginTcs.Task;
    }

    private void HandleEngageClicked()
    {
        _fightBeginTcs?.TrySetResult();
    }

    public override void ShowMe()
    {
        base.ShowMe();

        if (panelAnimRoot == null)
        {
            return;
        }

        _showTween?.Kill();

        panelAnimRoot.localScale = Vector3.zero;
        _showTween = panelAnimRoot
            .DOScale(Vector3.one, showDuration)
            .SetEase(showEase);
    }
}