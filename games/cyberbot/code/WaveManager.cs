using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class WaveManager : MonoBehaviour
{
    private EnemyNearMovement.Factory _enemyNearFactory;
    private EnemyDistantMovement.Factory _enemyDistantFactory;
    private Transform[] _spawnPoints;
    private int _currentWave = 0;

    private EnemyNearSettings _enemyNearSettings;
    private EnemyDistantSettings _enemyDistantSettings;
    private float _waveTimer = 30f;

    private List<EnemyNearMovement> _enemiesNear = new List<EnemyNearMovement>();
    private List<EnemyDistantMovement> _enemiesDistant = new List<EnemyDistantMovement>();

    private Coroutine _spawnWaveCoroutine;

    private float _healthMultiplier = 1.2f;
    private float _damageMultiplier = 1.1f;

    private bool _isWaveStarting = false;

    private Text _textForNextWave;
    private Text _textForLoseWave;

    [Inject]
    public void Construct(
    EnemyNearMovement.Factory enemyFactory,
    EnemyDistantMovement.Factory enemyDistantFactory,
    Transform[] spawnPoints,
    EnemyNearSettings enemyNearSettings,
    EnemyDistantSettings enemyDistantSettings,
    WaveSettings waveSettings,
    UISettings uISettings)
    {
        _enemyNearFactory = enemyFactory;
        _enemyDistantFactory = enemyDistantFactory;
        _spawnPoints = spawnPoints;
        _enemyNearSettings = enemyNearSettings;
        _enemyDistantSettings = enemyDistantSettings;
        _healthMultiplier = waveSettings.HealthMultiplier;
        _damageMultiplier = waveSettings.DamageMultiplier;
        _textForNextWave = uISettings.TextForNextWave;
        _textForLoseWave = uISettings.TextLose;
    }

    private void Update()
    {
        if (((_enemiesNear.Count == 0 && _enemiesDistant.Count == 0) || _waveTimer <= 0) && !_isWaveStarting)
        {
            _currentWave++;
            TextUpdate();
            StartCoroutine(StartNextWaveWithDelay());
        }

        if (_waveTimer > 0)
        {
            _waveTimer -= Time.deltaTime;
        }
    }

    public void StartNextWave()
    {
        if (_spawnWaveCoroutine != null)
        {
            StopCoroutine(_spawnWaveCoroutine);
        }

        _waveTimer = 30f;

        _spawnWaveCoroutine = StartCoroutine(SpawnWave());
    }

    private void SpawnEnemy(float health, float damage)
    {
        var randomPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
        var enemyNear = _enemyNearFactory.Create();
        enemyNear.transform.position = randomPoint.position;
        enemyNear.SetStatsNear(health, damage);

        _enemiesNear.Add(enemyNear);

        StartCoroutine(RemoveEnemyNearWhenDestroyed(enemyNear));
    }

    private void SpawnDistantEnemy(float health, float damage)
    {
        var randomPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
        var enemyDistant = _enemyDistantFactory.Create();
        enemyDistant.transform.position = randomPoint.position;
        enemyDistant.SetStatsDistant(health, damage);

        _enemiesDistant.Add(enemyDistant);

        StartCoroutine(RemoveEnemyDistantWhenDestroyed(enemyDistant));
    }

    public void TextUpdate()
    {
        _textForNextWave.text = "Wave " + _currentWave.ToString();
        _textForLoseWave.text = "Wave " + _currentWave.ToString();
    }

    private IEnumerator SpawnWave()
    {
        float enemiesToSpawn = Mathf.Round(_currentWave * 1.2f);
        float currentHealth = _enemyNearSettings.Health * Mathf.Pow(_healthMultiplier, _currentWave - 1);
        float currentDamage = _enemyNearSettings.Damage * Mathf.Pow(_damageMultiplier, _currentWave - 1);

        float distantEnemiesToSpawn = Mathf.Ceil(_currentWave * 0.5f);
        float distantHealth = _enemyDistantSettings.Health * Mathf.Pow(_healthMultiplier, _currentWave - 1);
        float distantDamage = _enemyDistantSettings.Damage * Mathf.Pow(_damageMultiplier, _currentWave - 1);

        for (int i = 0; i < enemiesToSpawn; i++)
        {
            SpawnEnemy(currentHealth, currentDamage);
            yield return new WaitForSeconds(0.5f);
        }

        for (int i = 0; i < distantEnemiesToSpawn; i++)
        {
            SpawnDistantEnemy(distantHealth, distantDamage);
            yield return new WaitForSeconds(0.5f);
        }
    }

    private IEnumerator RemoveEnemyNearWhenDestroyed(EnemyNearMovement enemy)
    {
        yield return new WaitUntil(() => enemy == null);
        _enemiesNear.Remove(enemy);
    }

    private IEnumerator RemoveEnemyDistantWhenDestroyed(EnemyDistantMovement enemy)
    {
        yield return new WaitUntil(() => enemy == null);
        _enemiesDistant.Remove(enemy);
    }

    private IEnumerator StartNextWaveWithDelay()
    {
        _isWaveStarting = true;
        yield return new WaitForSeconds(5f);
        StartNextWave();
        _isWaveStarting = false;
    }
}