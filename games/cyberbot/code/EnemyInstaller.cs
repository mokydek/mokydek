using Zenject;
using UnityEngine;

public class EnemyInstaller : MonoInstaller
{
    [Header("EnemyNear")]
    [SerializeField] private GameObject _enemyNearPrefab;
    [SerializeField] private float _enemyNearSpeed = 2f;
    [SerializeField] private float _enemyNearHealth;
    [SerializeField] private float _enemyNearDamage;
    [Header("EnemyDistant")]
    [SerializeField] private GameObject _enemyDistantPrefab;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private float _enemyDistantSpeed = 2f;
    [SerializeField] private float _enemyDistantHealth;
    [SerializeField] private float _enemyDistantDamage;

    [SerializeField] private GameObject _enemyDropExp;

    public override void InstallBindings()
    {
        Container.Bind<GameObject>().FromInstance(_enemyNearPrefab);
        Container.BindFactory<EnemyNearMovement, EnemyNearMovement.Factory>()
            .FromComponentInNewPrefab(_enemyNearPrefab)
            .AsTransient();

        Container.Bind<GameObject>().FromInstance(_enemyDistantPrefab);
        Container.BindFactory<EnemyDistantMovement, EnemyDistantMovement.Factory>()
            .FromComponentInNewPrefab(_enemyDistantPrefab)
            .AsTransient();

        var enemyNearSettings = new EnemyNearSettings(_enemyNearSpeed, _enemyNearHealth, _enemyNearDamage);
        Container.Bind<EnemyNearSettings>().FromInstance(enemyNearSettings).AsSingle();

        var enemyDistantSettings = new EnemyDistantSettings(_enemyDistantSpeed, _enemyDistantHealth, _enemyDistantDamage);
        Container.Bind<EnemyDistantSettings>().FromInstance(enemyDistantSettings).AsSingle();

        var enemyDrops = new EnemyDrops(_enemyDropExp);
        Container.Bind<EnemyDrops>().FromInstance(enemyDrops).AsSingle();

        var enemyBullet = new EnemyBulletSettings(_bulletPrefab);
        Container.Bind<EnemyBulletSettings>().FromInstance(enemyBullet).AsSingle();
    }
}
public class EnemyNearSettings
{
    public float Speed { get; }
    public float Health { get;  }
    public float Damage { get;  }

    public EnemyNearSettings(float speed, float health, float damage)
    {
        Speed = speed;
        Health = health;
        Damage = damage;
    }
}

public class EnemyDistantSettings
{
    public float Speed { get; }
    public float Health { get; }
    public float Damage { get; }

    public EnemyDistantSettings(float speed, float health, float damage)
    {
        Speed = speed;
        Health = health;
        Damage = damage;
    }
}

public class EnemyDrops
{
    public GameObject EnemyDropExp { get; }

    public EnemyDrops(GameObject enemyDropExp)
    {
        EnemyDropExp = enemyDropExp;
    }
}

public class EnemyBulletSettings
{
    public GameObject Bullet { get; }

    public EnemyBulletSettings(GameObject bullet)
    {
        Bullet = bullet;
    }
}