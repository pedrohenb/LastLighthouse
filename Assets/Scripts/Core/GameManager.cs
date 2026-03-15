using UnityEngine;
using System;

public enum GameState { Day, Dusk, Night, Dawn, GameOver }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Day;
    public int CurrentNight { get; private set; }

    public event Action<GameState, GameState> OnStateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void SetState(GameState newState)
    {
        if (newState == CurrentState) return;
        var prev = CurrentState;
        CurrentState = newState;
        if (newState == GameState.Night) CurrentNight++;
        OnStateChanged?.Invoke(prev, newState);
    }

    public void TriggerGameOver()
    {
        SetState(GameState.GameOver);
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}
