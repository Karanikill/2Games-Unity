using TMPro;
using UnityEngine;

/// <summary>
/// Unstyled prototype text-only HUD for the Collector mini-game:
/// displays score, remaining time, Dash hint (V) with cooldown state,
/// active speed-boost countdown, and end-of-round score text.
/// </summary>
public class CollectorHudUI : MonoBehaviour
{
    [Header("Gameplay Sources")]
    [SerializeField] private Round _round;
    [SerializeField] private Mover _mover;

    [Header("Text Labels")]
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private TMP_Text _dashHintText;
    [SerializeField] private TMP_Text _boostText;
    [SerializeField] private TMP_Text _roundEndText;

    private void Awake()
    {
        if (_boostText != null)
        {
            _boostText.gameObject.SetActive(false);
        }

        if (_roundEndText != null)
        {
            _roundEndText.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (_round != null)
        {
            _round.ScoreChanged += HandleScoreChanged;
            _round.TimeRemainingChanged += HandleTimeRemainingChanged;
            _round.RoundEnded += HandleRoundEnded;
        }
    }

    private void OnDisable()
    {
        if (_round != null)
        {
            _round.ScoreChanged -= HandleScoreChanged;
            _round.TimeRemainingChanged -= HandleTimeRemainingChanged;
            _round.RoundEnded -= HandleRoundEnded;
        }
    }

    private void Start()
    {
        if (_round != null)
        {
            SetScore(_round.Score);
            SetTimeRemaining(_round.RemainingSeconds > 0 ? _round.RemainingSeconds : _round.RoundDurationSeconds);
        }

        RefreshDashHint();
        RefreshBoostText();
    }

    private void Update()
    {
        RefreshDashHint();
        RefreshBoostText();
    }

    public void SetScore(int score)
    {
        if (_scoreText != null)
        {
            _scoreText.text = $"СЧЁТ: {score}";
        }
    }

    public void SetTimeRemaining(int seconds)
    {
        if (_timerText != null)
        {
            _timerText.text = $"ВРЕМЯ: {seconds}";
        }
    }

    public void ShowRoundEnd(int finalScore)
    {
        if (_dashHintText != null)
        {
            _dashHintText.gameObject.SetActive(false);
        }

        if (_boostText != null)
        {
            _boostText.gameObject.SetActive(false);
        }

        if (_roundEndText != null)
        {
            _roundEndText.text = $"РАУНД ОКОНЧЕН\nИТОГОВЫЙ СЧЁТ: {finalScore}";
            _roundEndText.gameObject.SetActive(true);
        }
    }

    private void HandleScoreChanged(int newScore)
    {
        SetScore(newScore);
    }

    private void HandleTimeRemainingChanged(int remainingSeconds)
    {
        SetTimeRemaining(remainingSeconds);
    }

    private void HandleRoundEnded()
    {
        ShowRoundEnd(_round != null ? _round.Score : 0);
    }

    private void RefreshDashHint()
    {
        if (_mover == null || _dashHintText == null)
        {
            return;
        }

        if (_mover.IsDashing)
        {
            _dashHintText.text = "V — РЫВОК";
        }
        else if (_mover.CanDash)
        {
            _dashHintText.text = "V — РЫВОК (ГОТОВ)";
        }
        else
        {
            _dashHintText.text = $"V — РЫВОК (КД {_mover.DashCooldownRemaining:0.0}с)";
        }
    }

    private void RefreshBoostText()
    {
        if (_mover == null || _boostText == null)
        {
            return;
        }

        float boostRemaining = _mover.SpeedBoostRemaining;
        bool active = boostRemaining > 0.01f;

        if (_boostText.gameObject.activeSelf != active)
        {
            _boostText.gameObject.SetActive(active);
        }

        if (active)
        {
            _boostText.text = $"УСКОРЕНИЕ: {boostRemaining:0.0}с";
        }
    }
}
