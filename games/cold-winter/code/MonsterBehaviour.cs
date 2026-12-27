using Zenject;
using UnityEngine;
using UnityEngine.AI;

public class MonsterBehaviour : MonoBehaviour
{
    private Transform[] _patrolPoints;
    private float _detectionRadius = 5f;
    private Transform _player;

    private NavMeshAgent agent;
    private int currentPointIndex = 0;
    private bool isChasing = false;

    [Inject]
    public void Construct(PlayerSettings playerSettings, MonsterSettings monsterSettings)
    {
        _patrolPoints = monsterSettings.PatrolPoint;
        _detectionRadius = monsterSettings.DetectionRadius;
        _player = playerSettings.Player.transform;
    }

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (_patrolPoints.Length > 0)
        {
            agent.SetDestination(_patrolPoints[currentPointIndex].position);
        }
    }

    private void Update()
    {
        if (_player != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, _player.position);

            if (distanceToPlayer <= _detectionRadius)
            {
                isChasing = true;
            }
            else
            {
                isChasing = false;
            }
        }

        if (isChasing && _player != null)
        {
            agent.SetDestination(_player.position);
        }
        else if (!isChasing)
        {
            Patrol();
        }
    }

    private void Patrol()
    {
        if (_patrolPoints.Length == 0) return;

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentPointIndex = (currentPointIndex + 1) % _patrolPoints.Length;
            agent.SetDestination(_patrolPoints[currentPointIndex].position);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _detectionRadius);
    }
}
