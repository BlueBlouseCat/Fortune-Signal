using System;
using Controller;
using Cysharp.Threading.Tasks;
using FieldEvent;
using Player;
using Terrain;
using UI;
using UnityEngine;
using UnityEngine.Tilemaps;

public enum GameState
{
    Goon,
    GameOver,
    GameClear
}

public struct GameResult
{
    public bool isGameSucceed;
}

public class GameManager : MonoBehaviour
{
    public static GameManager instance { get; private set; }

    [SerializeField] private Tilemap m_tilemap;
    public Tilemap tilemap => m_tilemap;
    [SerializeField] private TilemapInteract m_tilemapInteract;
    [SerializeField] private PlayerMovement m_playerMovement;
    public PlayerMovement playerMovement => m_playerMovement;
    [SerializeField] private PlayerState m_playerState;

    [SerializeField] private TerrainRuleConfig m_terrainRuleConfig;

    /* [SerializeField] private FieldEventTerrainProcessor m_fieldEventTerrainProcessor;*/
    public PlayerState playerState => m_playerState;
    [SerializeField] private FieldEventManager m_fieldEventManager;

    [SerializeField] private TilemapTraversalSignalTracker m_tilemapDataManager;
    public TilemapTraversalSignalTracker tilemapDataManager => m_tilemapDataManager;

    private UniTask m_mainGameLoop;

    private bool m_isGameOver;

    public bool isGameOver => m_isGameOver;

    [SerializeField] private SignalReceiver m_signalReceiver;
    public SignalReceiver signalReceiver => m_signalReceiver;

    private void Awake()
    {
        instance = this;
    }

    void Start()
    {
        GameAsyncLoop().Forget();
    }

    public async UniTask GameAsyncLoop()
    {
        Debug.Log("[GameLoader] Starting GameAsyncLoop...");

        var gameState = GameState.Goon;
        while (gameState == GameState.Goon)
        {
            var input = await m_tilemapInteract.WaitForPlayerInput();

            await foreach (var pos in m_playerMovement.ApplyMovement(input))
            {
                gameState = await m_fieldEventManager.TriggerEvent(pos);
                if (gameState != GameState.Goon)
                {
                    break;
                }
            }

            m_playerState.ConsumeSanPerTurn();
            if (gameState == GameState.Goon && !m_playerState.CheckPlayerAlive())
            {
                GamePanel.Instance?.PlayDeathAsync();
                gameState = GameState.GameOver;
            }
        }

        if (gameState == GameState.GameOver)
        {
            await ResultView.Instance!.Failure();
        }
        else
        {
            await ResultView.Instance!.Success(m_playerState.Wealth);
        }

        await UniTask.Delay(2000);

        Debug.Log($"[GameLoader] Game finished with state: {gameState}. Returning to main menu...");
        GameLoader.instance.LoadStartScene().Forget();
    }
}