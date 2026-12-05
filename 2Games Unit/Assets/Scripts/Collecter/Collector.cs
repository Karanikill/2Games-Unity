using System;
using UnityEngine;

[RequireComponent(typeof(Mover))]
public class Collector : MonoBehaviour
{
    [SerializeField] private Round _round;

    private Mover _mover;
    private bool _isRoundActive = true;

    public event Action<int> BeerCollected;

    private void Awake()
    {
        _mover = GetComponent<Mover>();
    }

    private void OnEnable()
    {
        if (_round != null)
        {
            _round.RoundEnded += HandleRoundEnded;
        }
    }

    private void OnDisable()
    {
        if (_round != null)
        {
            _round.RoundEnded -= HandleRoundEnded;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_isRoundActive)
        {
            return;
        }

        Beer beer = other.GetComponentInParent<Beer>();
        if (beer == null || !beer.TryCollect())
        {
            return;
        }

        if (beer.GrantsSpeedBoost)
        {
            _mover.ApplySpeedBoost(beer.SpeedBoostMultiplier, beer.SpeedBoostDuration);
        }

        BeerCollected?.Invoke(beer.ScoreValue);
    }

    private void HandleRoundEnded()
    {
        _isRoundActive = false;
    }
}
