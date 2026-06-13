using UnityEngine;
using UnityEngine.AI;

public class BasicEnemy : MonoBehaviour
{
    [Header("=== ЗДОРОВЬЕ ===")]
    public float enemyHealth = 100f;
    private float currentHealth;

    [Header("=== ТОЧКИ ПАТРУЛЯ ===")]
    public Transform[] patrolPoints;
    public bool usePatrolPoints = true;
    public float waitAtPointTime = 2f;
    
    [Header("=== ДВИЖЕНИЕ ===")]
    public float walkSpeed = 3f;
    public float chaseSpeed = 7f;

    [Header("=== ЗРЕНИЕ ===")]
    public float detectionRange = 15f;
    public float loseSightRange = 20f;

    [Header("=== АТАКА ===")]
    public float attackRange = 2f;
    public float attackCooldown = 1f;
    public int attackDamage = 10;

    private Transform player;
    private NavMeshAgent agent;
    private int currentPatrolIndex;
    private bool isChasing;
    private float attackTimer;
    private bool isWaiting;
    private float waitTimer;
    private UltraKillRealistic playerHealth;

    void Start()
    {
        currentHealth = enemyHealth;
        
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = gameObject.AddComponent<NavMeshAgent>();
        }
        
        agent.speed = walkSpeed;
        agent.angularSpeed = 360;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.5f;
        agent.autoBraking = true;
        agent.radius = 0.5f;
        agent.height = 1.8f;
        
        FindPlayer();
        
        attackTimer = 0f;
        isWaiting = false;
        waitTimer = 0f;
        
        if (usePatrolPoints && patrolPoints.Length > 0)
        {
            currentPatrolIndex = 0;
            if (agent.isOnNavMesh)
            {
                agent.SetDestination(patrolPoints[currentPatrolIndex].position);
            }
            Debug.Log($"Враг идет к точке патруля {currentPatrolIndex}");
        }
    }

    void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<UltraKillRealistic>();
            if (playerHealth != null)
            {
                Debug.Log("Враг нашел игрока!");
            }
        }
    }

    void Update()
    {
        if (player == null || playerHealth == null)
        {
            FindPlayer();
            return;
        }
        
        attackTimer -= Time.deltaTime;
        
        CheckDetection();
        
        if (isChasing)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }
        
        UpdateVisuals();
    }

    void Patrol()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        
        if (usePatrolPoints && patrolPoints.Length > 0)
        {
            if (isWaiting)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0)
                {
                    isWaiting = false;
                    NextPatrolPoint();
                }
                return;
            }
            
            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                isWaiting = true;
                waitTimer = waitAtPointTime;
                agent.isStopped = true;
                return;
            }
            
            agent.isStopped = false;
            agent.speed = walkSpeed;
        }
    }

    void NextPatrolPoint()
    {
        if (!agent.isOnNavMesh) return;
        
        currentPatrolIndex++;
        if (currentPatrolIndex >= patrolPoints.Length)
        {
            currentPatrolIndex = 0;
        }
        
        agent.SetDestination(patrolPoints[currentPatrolIndex].position);
        agent.isStopped = false;
    }

    void ChasePlayer()
    {
        if (agent == null || !agent.isOnNavMesh || player == null) return;
        
        agent.speed = chaseSpeed;
        agent.SetDestination(player.position);
        agent.isStopped = false;
        
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        
        if (distanceToPlayer <= attackRange && attackTimer <= 0f)
        {
            Attack();
        }
        
        if (distanceToPlayer > loseSightRange)
        {
            StopChasing();
        }
    }

    void CheckDetection()
    {
        if (player == null) return;
        
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        
        if (distanceToPlayer <= detectionRange)
        {
            Vector3 directionToPlayer = (player.position - transform.position).normalized;
            
            RaycastHit hit;
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, directionToPlayer, out hit, detectionRange))
            {
                if (hit.transform == player)
                {
                    if (!isChasing)
                    {
                        StartChasing();
                    }
                    return;
                }
            }
        }
        
        if (distanceToPlayer < 2f && !isChasing)
        {
            StartChasing();
        }
    }

    void StartChasing()
    {
        isChasing = true;
        isWaiting = false;
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }
        Debug.Log($"Враг заметил игрока!");
    }

    void StopChasing()
    {
        isChasing = false;
        isWaiting = false;
        waitTimer = 0f;
        
        if (usePatrolPoints && patrolPoints.Length > 0 && agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(patrolPoints[currentPatrolIndex].position);
            agent.isStopped = false;
        }
        Debug.Log($"Враг потерял игрока");
    }

    void Attack()
    {
        attackTimer = attackCooldown;
        
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        
        if (distanceToPlayer <= attackRange)
        {
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage);
                Debug.Log($"Враг атаковал! Урон: {attackDamage}");
            }
        }
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        Debug.Log($"Враг получил урон {damage}! Осталось здоровья: {currentHealth}");
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log("Враг убит!");
        Destroy(gameObject);
    }

    void UpdateVisuals()
    {
        if (agent != null && agent.isOnNavMesh && agent.velocity.magnitude > 0.1f)
        {
            Vector3 direction = agent.velocity.normalized;
            Quaternion targetRot = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Gizmos.color = Color.green;
            foreach (Transform point in patrolPoints)
            {
                if (point != null)
                {
                    Gizmos.DrawWireSphere(point.position, 0.5f);
                }
            }
            
            for (int i = 0; i < patrolPoints.Length - 1; i++)
            {
                if (patrolPoints[i] != null && patrolPoints[i + 1] != null)
                {
                    Gizmos.color = Color.blue;
                    Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[i + 1].position);
                }
            }
            
            if (patrolPoints.Length > 1 && patrolPoints[0] != null && patrolPoints[patrolPoints.Length - 1] != null)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawLine(patrolPoints[patrolPoints.Length - 1].position, patrolPoints[0].position);
            }
        }
    }
}