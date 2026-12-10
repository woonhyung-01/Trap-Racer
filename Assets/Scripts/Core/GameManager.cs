using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("씬 참조")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private List<PlayerController> players = new List<PlayerController>();

    [Header("페이즈 시간 설정 (초)")]
    [SerializeField] private float buildDuration = 15f;
    [SerializeField] private float playDuration = 30f;
    [SerializeField] private float scoreDuration = 3f;

    [Header("테스트 설정 (4단계 UI 연결 전 임시)")]
    [SerializeField] private bool autoSkipSelectPhase = true;

    public event Action<GamePhase> OnPhaseChanged;
    public event Action<int> OnRoundChanged;

    public GamePhase CurrentPhase { get; private set; }
    public int CurrentRound { get; private set; } = 1;
    public float RemainingTime => phaseTimer;

    private float phaseTimer;
    private readonly HashSet<int> finishedPlayerIds = new HashSet<int>();
    private readonly HashSet<int> deadPlayerIds = new HashSet<int>();
    private readonly List<int> goalOrderPlayerIds = new List<int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (players.Count == 0)
        {
            players.AddRange(FindObjectsByType<PlayerController>(FindObjectsSortMode.None));
        }

        StartRound(1);
    }

    private void Update()
    {
        switch (CurrentPhase)
        {
            case GamePhase.Build:
                TickTimer(EnterPlayPhase);
                break;
            case GamePhase.Play:
                TickTimer(EnterScorePhase);
                break;
            case GamePhase.Score:
                TickTimer(() => StartRound(CurrentRound + 1));
                break;
        }
    }

    public void StartRound(int roundNumber)
    {
        CurrentRound = roundNumber;
        OnRoundChanged?.Invoke(CurrentRound);
        EnterSelectPhase();
    }

    public void EnterSelectPhase()
    {
        SetPhase(GamePhase.Select);
        SetAllPlayersControl(false);
        HideAllPlayers();

        if (autoSkipSelectPhase)
        {
            CompleteSelectPhase();
        }
    }

    public void CompleteSelectPhase()
    {
        if (CurrentPhase != GamePhase.Select) return;
        EnterBuildPhase();
    }

    public void EnterBuildPhase()
    {
        SetPhase(GamePhase.Build);
        phaseTimer = buildDuration;
        SetAllPlayersControl(false);
        HideAllPlayers();
    }

    public void CompleteBuildPhase()
    {
        if (CurrentPhase != GamePhase.Build) return;
        EnterPlayPhase();
    }

    public void EnterPlayPhase()
    {
        SetPhase(GamePhase.Play);
        phaseTimer = playDuration;

        finishedPlayerIds.Clear();
        deadPlayerIds.Clear();
        goalOrderPlayerIds.Clear();

        SpawnAllPlayers();
        SetAllPlayersControl(true);
    }

    public void EnterScorePhase()
    {
        if (CurrentPhase == GamePhase.Score) return;

        SetPhase(GamePhase.Score);
        phaseTimer = scoreDuration;
        SetAllPlayersControl(false);

        Debug.Log($"[Round {CurrentRound} 종료] 골인: {goalOrderPlayerIds.Count}명 / 사망: {deadPlayerIds.Count}명");
    }

    public void NotifyPlayerReachedGoal(PlayerController player)
    {
        if (CurrentPhase != GamePhase.Play || player == null) return;
        if (finishedPlayerIds.Contains(player.PlayerId) || deadPlayerIds.Contains(player.PlayerId)) return;

        finishedPlayerIds.Add(player.PlayerId);
        goalOrderPlayerIds.Add(player.PlayerId);
        player.SetControlEnabled(false);
        player.gameObject.SetActive(false);

        Debug.Log($"Player {player.PlayerId} 골인! (순위: {goalOrderPlayerIds.Count}등)");
        CheckPlayPhaseEndCondition();
    }

    public void NotifyPlayerDied(PlayerController player, int trapOwnerId = -1)
    {
        if (CurrentPhase != GamePhase.Play || player == null) return;
        if (finishedPlayerIds.Contains(player.PlayerId) || deadPlayerIds.Contains(player.PlayerId)) return;

        deadPlayerIds.Add(player.PlayerId);
        player.SetControlEnabled(false);
        player.gameObject.SetActive(false);

        Debug.Log($"Player {player.PlayerId} 탈락! (함정 주인 ID: {trapOwnerId})");
        CheckPlayPhaseEndCondition();
    }

    private void CheckPlayPhaseEndCondition()
    {
        int resolvedCount = finishedPlayerIds.Count + deadPlayerIds.Count;
        if (resolvedCount >= players.Count)
        {
            EnterScorePhase();
        }
    }

    private void TickTimer(Action onCompleted)
    {
        phaseTimer -= Time.deltaTime;
        if (phaseTimer <= 0f)
        {
            phaseTimer = 0f;
            onCompleted?.Invoke();
        }
    }

    private void SetPhase(GamePhase nextPhase)
    {
        CurrentPhase = nextPhase;
        Debug.Log($"=== Phase 전환: {CurrentPhase} (Round {CurrentRound}) ===");
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    private void SpawnAllPlayers()
    {
        Vector3 pos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i] == null) continue;
            players[i].RespawnAt(pos);
        }
    }

    private void HideAllPlayers()
    {
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i] == null) continue;
            players[i].gameObject.SetActive(false);
        }
    }

    private void SetAllPlayersControl(bool enabled)
    {
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i] == null) continue;
            players[i].SetControlEnabled(enabled);
        }
    }
}