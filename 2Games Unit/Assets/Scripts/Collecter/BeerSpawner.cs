using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BeerSpawner : MonoBehaviour
{
    private const float HalfMultiplier = 0.5f;
    private const float GizmoBoxHeight = 0.2f;

    [Header("Связи")]
    [SerializeField] private Round _round;
    [SerializeField] private Beer _regularBeerPrefab;
    [SerializeField] private Beer _goldenBeerPrefab;

    [Header("Баланс спавна")]
    [SerializeField, Range(0f, 1f)] private float _goldenBeerChance = 0.25f;
    [SerializeField, Min(0.1f)] private float _spawnInterval = 2f;
    [SerializeField, Min(1)] private int _maxBeerCount = 5;

    [Header("Границы площадки")]
    [SerializeField] private Vector2 _spawnAreaSize = new Vector2(28f, 18f);
    [SerializeField] private float _spawnHeight = 0.85f;

    private readonly List<Beer> _activeBeers = new List<Beer>();
    private int _beerCount;
    private Coroutine _spawnCoroutine;

    public int ActiveBeerCount => _beerCount;

    private void OnEnable()
    {
        if (_round != null)
        {
            _round.RoundEnded += StopSpawning;
        }
    }

    private void OnDisable()
    {
        if (_round != null)
        {
            _round.RoundEnded -= StopSpawning;
        }

        StopSpawning();

        for (int index = 0; index < _activeBeers.Count; index++)
        {
            if (_activeBeers[index] != null)
            {
                _activeBeers[index].Disappeared -= DecreaseBeerCount;
            }
        }

        _activeBeers.Clear();
        _beerCount = 0;
    }

    private void Start()
    {
        _spawnCoroutine = StartCoroutine(SpawnRoutine());
    }

    private void StopSpawning()
    {
        if (_spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine);
            _spawnCoroutine = null;
        }
    }

    private IEnumerator SpawnRoutine()
    {
        WaitForSeconds intervalWait = new WaitForSeconds(_spawnInterval);

        while (true)
        {
            yield return intervalWait;

            if (_beerCount < _maxBeerCount)
            {
                SpawnBeer();
            }
        }
    }

    private void SpawnBeer()
    {
        Beer prefab = (_goldenBeerPrefab != null && Random.value < _goldenBeerChance)
            ? _goldenBeerPrefab
            : _regularBeerPrefab;

        if (prefab == null)
        {
            Debug.LogWarning("BeerSpawner: не назначен префаб предмета для спавна!", this);
            return;
        }

        Vector3 spawnPosition = GetRandomWorldPosition();
        Beer spawnedBeer = Instantiate(prefab, spawnPosition, transform.rotation);
        spawnedBeer.Disappeared += DecreaseBeerCount;
        _activeBeers.Add(spawnedBeer);
        _beerCount++;
    }

    private Vector3 GetRandomWorldPosition()
    {
        float halfWidth = _spawnAreaSize.x * HalfMultiplier;
        float halfDepth = _spawnAreaSize.y * HalfMultiplier;

        Vector3 localOffset = new Vector3(
            Random.Range(-halfWidth, halfWidth),
            _spawnHeight,
            Random.Range(-halfDepth, halfDepth));

        return transform.position + transform.rotation * localOffset;
    }

    private void DecreaseBeerCount(Beer beer)
    {
        beer.Disappeared -= DecreaseBeerCount;
        _activeBeers.Remove(beer);
        _beerCount = Mathf.Max(0, _beerCount - 1);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(
            new Vector3(0f, _spawnHeight, 0f),
            new Vector3(_spawnAreaSize.x, GizmoBoxHeight, _spawnAreaSize.y));
    }
}
