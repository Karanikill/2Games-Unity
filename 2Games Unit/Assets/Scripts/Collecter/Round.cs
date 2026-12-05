using System;
using System.Collections;
using UnityEngine;

public class Round : MonoBehaviour
{
    private const float OneSecond = 1f;

    [SerializeField] private Collector _collector;
    [SerializeField] private int _roundDurationSeconds = 60;

    private int _score;
    private int _remainingSeconds;
    private bool _isRoundEnded;
    private Coroutine _timerCoroutine;

    public event Action<int> ScoreChanged;
    public event Action<int> TimeRemainingChanged;
    public event Action RoundEnded;

    public int Score => _score;
    public int RemainingSeconds => _remainingSeconds;
    public int RoundDurationSeconds => _roundDurationSeconds;
    public bool IsRoundEnded => _isRoundEnded;

    private void OnEnable()
    {
        if (_collector != null)
        {
            _collector.BeerCollected += AddScore;
        }
    }

    private void OnDisable()
    {
        if (_collector != null)
        {
            _collector.BeerCollected -= AddScore;
        }

        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }
    }

    private void Start()
    {
        _timerCoroutine = StartCoroutine(RunCountdown());
    }

    private void AddScore(int points)
    {
        if (_isRoundEnded)
        {
            return;
        }

        _score += points;
        ScoreChanged?.Invoke(_score);
        Debug.Log($"Предмет собран (+{points}). Текущий счёт: {_score}");
    }

    private IEnumerator RunCountdown()
    {
        WaitForSeconds secondWait = new WaitForSeconds(OneSecond);

        for (int remainingSeconds = _roundDurationSeconds; remainingSeconds > 0; remainingSeconds--)
        {
            _remainingSeconds = remainingSeconds;
            TimeRemainingChanged?.Invoke(_remainingSeconds);
            Debug.Log($"Осталось времени: {remainingSeconds} сек.");
            yield return secondWait;
        }

        _remainingSeconds = 0;
        _isRoundEnded = true;
        _timerCoroutine = null;
        TimeRemainingChanged?.Invoke(0);
        Debug.Log($"Время вышло! Итоговый счёт: {_score}");
        RoundEnded?.Invoke();
    }
}
