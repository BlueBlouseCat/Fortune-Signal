using UnityEngine.UI;
using UnityEngine;
using Player;
using Spine.Unity;
using Cysharp.Threading.Tasks;
using System.Threading;
using Spine;
using DG.Tweening;
using Controller;
using System.Collections.Generic;
using TMPro;
using System;

public enum PlayerBaseAnimState
{
    Idle = 0,
    Walk = 1,
    PreAttack = 2,
    Dead = 3
}
public enum GiftType
{
    Car = 0,
    Rat = 1,
    Rocket = 2,
    Rose = 3,
    Ship = 4
}
public class GamePanel : BasePanel<GamePanel>
{
    [Header("StatusBar")]
    [SerializeField] private Image texSan;
    [SerializeField] private Image texStamina;
    [SerializeField] private Image texHp;
    [SerializeField] private float width = 100; // 配置状态条的宽度
    [SerializeField] private PlayerState playerState; 
    private RectTransform sanRect;
    private RectTransform staminaRect;
    private RectTransform hpRect; 
    
    [Header("Player Preview")]
    [SerializeField] SkeletonGraphic playerPreview;
    [SerializeField] private string idleAnimation = "idle";
    [SerializeField] private string walkAnimation = "walk";
    [SerializeField] private string preAttackAnimation = "pre_attack";
    [SerializeField] private string attackAnimation = "attack";
    [SerializeField] private string hitAnimation = "hit";
    [SerializeField] private string deadAnimation = "dead";
    [SerializeField] private PlayerMovement playerMovement;
    
    private PlayerBaseAnimState _currentBaseState = PlayerBaseAnimState.Idle;
    private bool _isDead;
    private Spine.AnimationState _animationState;

    private Transform _playerTransform;
    private bool _wasMoving;
    private bool _isPlayingOneShot;


    [Header("Items")]
    [SerializeField] private Image texItem;
    [SerializeField] private Image texSphere;
    [SerializeField] private float sphereRotateDuration = 10f;

    [SerializeField] private Button btnSettings;

    [SerializeField] private Vector2 texItemMaxSize = new Vector2(100f, 100f);
    private Vector2 _texItemDefaultSize;


    [Header("Log")]
    [SerializeField] private RectTransform texBackground;
    [SerializeField] private RectTransform logContent;
    [SerializeField] private GameObject logLinePrefab;
    [SerializeField] private int maxLineCount = 6;
    [SerializeField] private float lineAnimDuration = 0.25f;
    
    private readonly List<RectTransform> _logLines = new();

    [Header("Auto Subtitle")]
    [SerializeField] private GameLogTextConfig autoLogTextConfig;
    [SerializeField] private float autoLogInterval = 5f;
    [SerializeField] private bool autoStartSubtitle = true;

    private CancellationTokenSource _autoLogCts;

    [Header("Gift")]
    [SerializeField] private RectTransform giftRoot;
    [SerializeField] private GameObject giftIconPrefab;

    [SerializeField] private Sprite giftCarSprite;
    [SerializeField] private Sprite giftRatSprite;
    [SerializeField] private Sprite giftRocketSprite;
    [SerializeField] private Sprite giftRoseSprite;
    [SerializeField] private Sprite giftShipSprite;

    [SerializeField] private int maxGiftCount = 5;
    [SerializeField] private Vector2 giftMaxSize = new Vector2(100f, 100f);
    [SerializeField] private float giftSpacing = 12f;
    [SerializeField] private float giftMoveDuration = 0.25f;
    [SerializeField] private float giftStayDuration = 1.0f;

    [Header("Auto Gift")]
    [SerializeField] private bool autoStartGift = true;
    [SerializeField] private Vector2 autoGiftIntervalRange = new Vector2(0.8f, 2.0f);

    private readonly List<RectTransform> _giftIcons = new();
    private CancellationTokenSource _autoGiftCts;
    [SerializeField] private float giftIconPadding = 6f;


    protected override void Awake()
    {
        base.Awake();
        _texItemDefaultSize = texItem.rectTransform.sizeDelta;

        sanRect = texSan.rectTransform;
        staminaRect = texStamina.rectTransform;
        hpRect = texHp.rectTransform;

        if (playerState == null)
        {
            playerState = FindObjectOfType<PlayerState>();
        }

        if (playerMovement == null)
        {
            playerMovement = FindObjectOfType<PlayerMovement>();
        }

        if (playerMovement != null)
        {
            _playerTransform = playerMovement.transform;
        }

        if (logContent == null && texBackground != null)
        {
            logContent = texBackground.Find("LogContent") as RectTransform;
        }

        InitializePlayerPreview();
    }


    private void OnEnable()
    {
        ClearLogs();

        if (playerState != null)
        {
            ClearEncounterIcon();

            playerState.OnSanChanged += HandleSanChanged;
            playerState.OnStaminaChanged += HandleStaminaChanged;
            playerState.OnHpChanged += HandleHpChanged;

            HandleSanChanged(playerState.CurrentSan, playerState.MaxSan);
            HandleStaminaChanged(playerState.CurrentStamina, playerState.MaxStamina);
            HandleHpChanged(playerState.CurrentHp, playerState.MaxHp);
        }
        if (autoStartSubtitle)
        {
            StartAutoSubtitle();
        } 

        if (autoStartGift)
        {
            StartAutoGift();
        }

    }

    private void OnDisable()
    {
        if (playerState != null)
        {
            playerState.OnSanChanged -= HandleSanChanged;
            playerState.OnStaminaChanged -= HandleStaminaChanged;
            playerState.OnHpChanged -= HandleHpChanged;
        }

        if (texSphere != null)
        {
            texSphere.rectTransform.DOKill();
        }

        StopAutoSubtitle();
        StopAutoGift();
    }

    void Start()
    {
        btnSettings.onClick.AddListener(() =>
        {
            if(SettingPanel.Instance != null)
            {
                SettingPanel.Instance.ShowMe();
            }
        });

        SetBaseState(PlayerBaseAnimState.Idle);
        _wasMoving = IsPlayerMoving();

        texSphere.rectTransform.DOKill();
        texSphere.rectTransform.DORotate(new Vector3(0, 0, 360f), sphereRotateDuration, DG.Tweening.RotateMode.FastBeyond360).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart);
    }

    private void Update()
    {
        SyncMoveStateFromPlayerMovement();
    }


    private void HandleSanChanged(int current, int max) => UpdateBar(sanRect, current, max);
    private void HandleStaminaChanged(int current, int max) => UpdateBar(staminaRect, current, max);
    private void HandleHpChanged(float current, int max) => UpdateBar(hpRect, current, max);


    /// <summary>
    /// 更新状态条的方法
    /// </summary>
    private void UpdateBar(RectTransform bar, float current, int max)
    {
        float ratio = max <= 0 ? 0f : current / max;
        float currentWidth = width * ratio;
        bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, currentWidth);
    }

    /// <summary>
    /// 玩家动画相关
    /// </summary>
    /// <param name="animName"></param>
    private void InitializePlayerPreview()
    {
        if (playerPreview == null)
        {
            return;
        }

        playerPreview.Initialize(false);
        _animationState = playerPreview.AnimationState;
    }

    public void PlayLoop(string animName)
    {
        if(playerPreview == null || string.IsNullOrEmpty(animName)) return;

        if (_animationState == null)
        {
            InitializePlayerPreview();
        }
        playerPreview.AnimationState.SetAnimation(0, animName, true);
    }

    public void SetBaseState(PlayerBaseAnimState state)
    {
        if (_currentBaseState == state && _animationState != null)
        {
            return;
        }
        if (_isDead && state != PlayerBaseAnimState.Dead)
        {
            return;
        }

        _currentBaseState = state;

        string animName = state switch
        {
            PlayerBaseAnimState.Idle => idleAnimation,
            PlayerBaseAnimState.Walk => walkAnimation,
            PlayerBaseAnimState.PreAttack => preAttackAnimation,
            PlayerBaseAnimState.Dead => deadAnimation,
            _ => idleAnimation
        };

        bool loop = state != PlayerBaseAnimState.Dead;

        if (playerPreview == null || string.IsNullOrEmpty(animName))
        {
            return;
        }

        if (_animationState == null)
        {
            InitializePlayerPreview();
        }

        _animationState.SetAnimation(0, animName, loop);
    }

    private void SyncMoveStateFromPlayerMovement()
    {
        if (_playerTransform == null) return;
        if (_isDead) return;
        if (_isPlayingOneShot) return;
        if (_currentBaseState == PlayerBaseAnimState.PreAttack) return;

        bool isMoving = IsPlayerMoving();
        if (isMoving == _wasMoving) return;

        _wasMoving = isMoving;
        SetBaseState(isMoving ? PlayerBaseAnimState.Walk : PlayerBaseAnimState.Idle);
    }

    private bool IsPlayerMoving()
    {
        if (_playerTransform == null) return false;
        return DOTween.IsTweening(_playerTransform);
    }

    public async UniTask PlayAttackAsync(CancellationToken token = default)
    {
        if (_isDead || playerPreview == null || string.IsNullOrEmpty(attackAnimation))
        {
            return;
        }

        if (_animationState == null)
        {
            InitializePlayerPreview();
        }

        PlayerBaseAnimState returnState = _currentBaseState;
        _isPlayingOneShot = true;

        try
        {
            TrackEntry entry = _animationState.SetAnimation(0, attackAnimation, false);
            await WaitTrackCompleteAsync(entry, token);
        }
        finally
        {
            _isPlayingOneShot = false;
        }

        if (_isDead)
        {
            return;
        }

        if (returnState == PlayerBaseAnimState.PreAttack)
        {
            SetBaseState(PlayerBaseAnimState.PreAttack);
        }
        else
        {
            ForceSyncMoveState();
        }
    }

    public async UniTask PlayHitAsync(CancellationToken token = default)
    {
        if (_isDead || playerPreview == null || string.IsNullOrEmpty(hitAnimation))
        {
            return;
        }

        if (_animationState == null)
        {
            InitializePlayerPreview();
        }

        PlayerBaseAnimState returnState = _currentBaseState;
        _isPlayingOneShot = true;

        try
        {
            TrackEntry entry = _animationState.SetAnimation(0, hitAnimation, false);
            await WaitTrackCompleteAsync(entry, token);
        }
        finally
        {
            _isPlayingOneShot = false;
        }

        if (_isDead)
        {
            return;
        }

        if (returnState == PlayerBaseAnimState.PreAttack)
        {
            SetBaseState(PlayerBaseAnimState.PreAttack);
        }
        else
        {
            ForceSyncMoveState();
        }
    }

    private void ForceSyncMoveState()
    {
        if (_isDead) return;
        if (_currentBaseState == PlayerBaseAnimState.PreAttack) return;

        bool isMoving = IsPlayerMoving();
        _wasMoving = isMoving;
        SetBaseState(isMoving ? PlayerBaseAnimState.Walk : PlayerBaseAnimState.Idle);
    }


    public async UniTask PlayDeathAsync(CancellationToken token = default)
    {
        if (_isDead || playerPreview == null || string.IsNullOrEmpty(deadAnimation))
        {
            return;
        }

        _isDead = true;
        _currentBaseState = PlayerBaseAnimState.Dead;

        if (_animationState == null)
        {
            InitializePlayerPreview();
        }

        TrackEntry entry = _animationState.SetAnimation(0, deadAnimation, false);
        await WaitTrackCompleteAsync(entry, token);
    }

    private static UniTask WaitTrackCompleteAsync(TrackEntry entry, CancellationToken token = default)
    {
        var tcs = new UniTaskCompletionSource();

        void Clear()
        {
            entry.Complete -= OnComplete;
            entry.End -= OnEnd;
        }

        void OnComplete(TrackEntry _)
        {
            Clear();
            tcs.TrySetResult();
        }

        void OnEnd(TrackEntry _)
        {
            Clear();
            tcs.TrySetResult();
        }

        entry.Complete += OnComplete;
        entry.End += OnEnd;

        if (token.CanBeCanceled)
        {
            token.Register(() =>
            {
                Clear();
                tcs.TrySetCanceled(token);
            });
        }

        return tcs.Task;
    }

    /// <summary>
    /// 交互区相关
    /// </summary>
    /// <param name="sprite"></param>
    public void ShowEncounterIcon(Sprite sprite)
    {
        if (sprite == null)
        {
            ClearEncounterIcon();
            return;
        }

        texItem.sprite = sprite;
        texItem.enabled = true;
        texItem.gameObject.SetActive(true);

        FitTexItemToSprite(sprite);
    }


    public void ClearEncounterIcon()
    {
        texItem.sprite = null;
        texItem.enabled = false;
        texItem.rectTransform.sizeDelta = _texItemDefaultSize;
    }


    private void FitTexItemToSprite(Sprite sprite)
    {
        if (sprite == null || texItem == null)
        {
            return;
        }

        RectTransform rect = texItem.rectTransform;

        float sourceWidth = sprite.rect.width;
        float sourceHeight = sprite.rect.height;

        if (sourceWidth <= 0 || sourceHeight <= 0)
        {
            rect.sizeDelta = texItemMaxSize;
            return;
        }

        float scale = Mathf.Min(
            texItemMaxSize.x / sourceWidth,
            texItemMaxSize.y / sourceHeight
        );

        rect.sizeDelta = new Vector2(sourceWidth * scale, sourceHeight * scale);
    }


    /// <summary>
    /// 弹幕相关
    /// </summary>
    /// <param name="message"></param>
    public void AddLog(string message)
    {
        if (logLinePrefab == null)
        {
            return;
        }

        if (logContent == null)
        {
            return;
        }

        var go = Instantiate(logLinePrefab, logContent);
        var rect = go.GetComponent<RectTransform>();
        var cg = go.GetComponent<CanvasGroup>();
        var tmp = go.GetComponent<TextMeshProUGUI>();

        if (rect == null || cg == null || tmp == null)
        {
            Destroy(go);
            return;
        }

        tmp.text = message;
        _logLines.Add(rect);

        if (_logLines.Count > maxLineCount)
        {
            var oldest = _logLines[0];
            _logLines.RemoveAt(0);

            if (oldest != null)
            {
                Destroy(oldest.gameObject);
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(logContent);
        PlayLineEnterAnim(rect, cg);
    }

    public void AddLog(GameLogTextConfig pool)
    {
        if (pool == null)
        {
            Debug.LogWarning("GamePanel: LogTextPool is null");
            return;
        }

        string message = pool.GetNext();
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        AddLog(message);
    }


    public void ClearLogs()
    {
        for (int i = _logLines.Count - 1; i >= 0; i--)
        {
            if (_logLines[i] != null)
            {
                Destroy(_logLines[i].gameObject);
            }
        }

        _logLines.Clear();
    }


    private void PlayLineEnterAnim(RectTransform line, CanvasGroup cg)
    {
        cg.alpha = 0f;

        var endPos = line.anchoredPosition;
        line.anchoredPosition = endPos + new Vector2(30f, 0f);

        cg.DOFade(1f, lineAnimDuration);
        line.DOAnchorPos(endPos, lineAnimDuration).SetEase(Ease.OutCubic);
    }

    public void StartAutoSubtitle()
    {
        StopAutoSubtitle();

        if (autoLogTextConfig == null)
        {
            Debug.LogWarning("GamePanel: autoLogTextConfig is null");
            return;
        }

        _autoLogCts = new CancellationTokenSource();
        AutoSubtitleLoopAsync(_autoLogCts.Token).Forget();
    }

    public void StopAutoSubtitle()
    {
        if (_autoLogCts != null)
        {
            _autoLogCts.Cancel();
            _autoLogCts.Dispose();
            _autoLogCts = null;
        }
    }

    private async UniTaskVoid AutoSubtitleLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(autoLogInterval), cancellationToken: token);

                if (token.IsCancellationRequested)
                {
                    break;
                }

                AddLog(autoLogTextConfig);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>
    /// 礼物相关
    /// </summary>
    /// <param name="giftType"></param>
    /// <returns></returns>
    private Sprite GetGiftSprite(GiftType giftType)
    {
        return giftType switch
        {
            GiftType.Car => giftCarSprite,
            GiftType.Rat => giftRatSprite,
            GiftType.Rocket => giftRocketSprite,
            GiftType.Rose => giftRoseSprite,
            GiftType.Ship => giftShipSprite,
            _ => null
        };
    }

    public void StartAutoGift()
    {
        StopAutoGift();

        if (giftRoot == null || giftIconPrefab == null)
        {
            Debug.LogWarning("GamePanel: giftRoot or giftIconPrefab is null");
            return;
        }

        _autoGiftCts = new CancellationTokenSource();
        AutoGiftLoopAsync(_autoGiftCts.Token).Forget();
    }

    public void StopAutoGift()
    {
        if (_autoGiftCts != null)
        {
            _autoGiftCts.Cancel();
            _autoGiftCts.Dispose();
            _autoGiftCts = null;
        }
    }

    private async UniTaskVoid AutoGiftLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                float delay = UnityEngine.Random.Range(autoGiftIntervalRange.x, autoGiftIntervalRange.y);
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);

                if (token.IsCancellationRequested)
                {
                    break;
                }

                GiftType type = GetRandomGiftType();
                PlayGiftInternal(type);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private GiftType GetRandomGiftType()
    {
        int value = UnityEngine.Random.Range(0, 5);
        return (GiftType)value;
    }

    private void PlayGiftInternal(GiftType giftType)
    {
        Sprite sprite = GetGiftSprite(giftType);
        if (sprite == null || giftRoot == null || giftIconPrefab == null)
        {
            return;
        }

        GameObject go = Instantiate(giftIconPrefab, giftRoot, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        Transform iconTransform = go.transform.Find("Icon");
        Image img = iconTransform != null ? iconTransform.GetComponent<Image>() : null;

        if (rect == null || cg == null || img == null)
        {
            Destroy(go);
            return;
        }

        img.sprite = sprite;
        img.preserveAspect = true;

        Vector2 finalSize = GetGiftDisplaySize(sprite);
        rect.sizeDelta = finalSize;

        rect.anchoredPosition = new Vector2(120f, -20f);
        rect.localScale = Vector3.one * 0.6f;
        cg.alpha = 0f;

        _giftIcons.Insert(0, rect);

        if (_giftIcons.Count > maxGiftCount)
        {
            RectTransform oldest = _giftIcons[_giftIcons.Count - 1];
            _giftIcons.RemoveAt(_giftIcons.Count - 1);

            if (oldest != null)
            {
                PlayGiftExit(oldest);
            }
        }

        RefreshGiftPositions();

        DOTween.To(
            () => cg.alpha,
            x => cg.alpha = x,
            1f,
            giftMoveDuration
        );

        DOTween.To(
            () => rect.localScale,
            x => rect.localScale = x,
            Vector3.one,
            giftMoveDuration
        ).SetEase(Ease.OutBack);

        DelayRemoveGiftAsync(rect).Forget();
    }


    private void PlayGiftExit(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        CanvasGroup cg = rect.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            Destroy(rect.gameObject);
            return;
        }

        Vector2 targetPos = rect.anchoredPosition + new Vector2(-30f, 20f);

        DOTween.To(
            () => rect.anchoredPosition,
            x => rect.anchoredPosition = x,
            targetPos,
            0.25f
        ).SetEase(Ease.InCubic);

        DOTween.To(
            () => cg.alpha,
            x => cg.alpha = x,
            0f,
            0.25f
        ).OnComplete(() =>
        {
            if (rect != null)
            {
                Destroy(rect.gameObject);
            }
        });
    }

    private void RefreshGiftPositions()
    {
        float currentY = 0f;

        for (int i = 0; i < _giftIcons.Count; i++)
        {
            RectTransform rect = _giftIcons[i];
            if (rect == null)
            {
                continue;
            }

            Vector2 targetPos = new Vector2(0f, currentY);

            DOTween.To(
                () => rect.anchoredPosition,
                x => rect.anchoredPosition = x,
                targetPos,
                giftMoveDuration
            ).SetEase(Ease.OutCubic);

            currentY += rect.sizeDelta.y + giftSpacing;
        }
    }


    private void FitGiftIconToSprite(Image iconImage, Sprite sprite)
    {
        if (iconImage == null || sprite == null)
        {
            return;
        }

        RectTransform iconRect = iconImage.rectTransform;

        float sourceWidth = sprite.rect.width;
        float sourceHeight = sprite.rect.height;

        if (sourceWidth <= 0f || sourceHeight <= 0f)
        {
            iconRect.sizeDelta = giftMaxSize;
            return;
        }

        float maxWidth = Mathf.Max(1f, giftMaxSize.x - giftIconPadding * 2f);
        float maxHeight = Mathf.Max(1f, giftMaxSize.y - giftIconPadding * 2f);

        float scale = Mathf.Min(maxWidth / sourceWidth, maxHeight / sourceHeight);

        Vector2 finalSize = new Vector2(sourceWidth * scale, sourceHeight * scale);
        iconRect.sizeDelta = finalSize;
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.localScale = Vector3.one;
    }

    private Vector2 GetGiftDisplaySize(Sprite sprite)
    {
        if (sprite == null)
        {
            return giftMaxSize;
        }

        float sourceWidth = sprite.rect.width;
        float sourceHeight = sprite.rect.height;

        if (sourceWidth <= 0f || sourceHeight <= 0f)
        {
            return giftMaxSize;
        }

        float scale = Mathf.Min(
            giftMaxSize.x / sourceWidth,
            giftMaxSize.y / sourceHeight
        );

        return new Vector2(sourceWidth * scale, sourceHeight * scale);
    }

    private async UniTaskVoid DelayRemoveGiftAsync(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        await UniTask.Delay(TimeSpan.FromSeconds(giftStayDuration));

        if (rect == null)
        {
            return;
        }

        if (_giftIcons.Contains(rect))
        {
            _giftIcons.Remove(rect);
            PlayGiftExit(rect);
            RefreshGiftPositions();
        }
    }

}
