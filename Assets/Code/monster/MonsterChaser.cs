using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;


[RequireComponent(typeof(NavMeshAgent))]
public class MonsterChaser : MonoBehaviour
{
    private enum State { Inactive, Chase, Flinch, Flee, Recover, Caught }

    [Header("Цель")]
    [SerializeField] private Transform target;
    [SerializeField] private bool activeOnStart = true;

    [Header("Движение")]
    [SerializeField] private bool crawl = false;
    [SerializeField] private float runSpeed = 5.5f;
    [SerializeField] private float crawlSpeed = 2.5f;
    [SerializeField] private float fleeSpeed = 7f;
    [SerializeField] private float repathInterval = 0.2f;

    [Header("Несколько монстров")]
    [SerializeField] private bool spreadAroundTarget = true;

    [Header("Засада (как призраки в Pac-Man)")]
    [SerializeField] private bool ambush = false;
    [SerializeField] private float ambushDistance = 8f;
    [SerializeField] private float ambushDisableDistance = 7f;
    [SerializeField] private float ambushArriveDistance = 3f;

    [Header("Сложность: догоняет со спины")]
    [SerializeField] private bool catchUpFromBehind = true;
    [SerializeField] private Transform viewer;
    [SerializeField] private float catchUpSpeed = 8f;
    [SerializeField] private float seenSpeed = 4f;
    [SerializeField] private float slowDownDistance = 9f;
    [SerializeField] private float matchDistance = 3.5f;
    [SerializeField] private float closeSpeed = 4f;
    [SerializeField] private float speedChangeRate = 6f;
    [SerializeField] private float viewAngle = 70f;
    [SerializeField] private float noticeDistance = 30f;
    [SerializeField] private LayerMask sightBlockers = ~0;

    [Header("Анимация под скорость")]
    [SerializeField] private float runAnimNaturalSpeed = 5.5f;
    [SerializeField] private float crawlAnimNaturalSpeed = 1.3f;

    [Header("Звук")]
    [SerializeField] private MonsterAudio monsterAudio;

    [Header("Поимка")]
    [SerializeField] private float catchDistance = 1.4f;
    [SerializeField] private UnityEvent onCaught;

    [Header("Реакция на свет")]
    [SerializeField] private Transform lightCheckPoint;
    [SerializeField] private float lightCheckInterval = 0.1f;
    [SerializeField] private float litTimeToFlee = 0.15f;
    [SerializeField] private float flinchTime = 0.4f;
    [SerializeField] private float recoverTime = 3f;
    [SerializeField] private Transform homePoint;

    [Header("Анимации (имена состояний в Animator Controller)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string runState = "Run";
    [SerializeField] private string crawlState = "Crawl";
    [SerializeField] private string flinchState = "Flinch";
    [SerializeField] private string attackState = "Attack";
    [SerializeField] private float animFade = 0.15f;

    private NavMeshAgent agent;
    private State state = State.Inactive;
    private Vector3 homePosition;
    private float defaultStoppingDistance;
    private float approachAngle;
    
    private Vector3 lastTargetPos;
    private float lastTrackTime;
    private Vector3 targetMoveDir = Vector3.forward;
    private Vector3 ambushPoint;
    private bool hasAmbushPoint;
    private bool seen;

    private float repathTimer;
    private float lightTimer;
    private float litAccumulated;
    private float stateTimer;
    private string currentAnim;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        homePosition = transform.position;
        defaultStoppingDistance = Mathf.Max(0.1f, catchDistance * 0.8f);
        agent.stoppingDistance = defaultStoppingDistance;
        agent.angularSpeed = Mathf.Max(agent.angularSpeed, 540f);
        
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        agent.avoidancePriority = Random.Range(30, 70);
        approachAngle = Random.Range(0f, 360f);

        agent.acceleration = Mathf.Max(agent.acceleration, 16f);  
        if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
        if (monsterAudio == null) monsterAudio = GetComponent<MonsterAudio>();
    }

    private void Start()
    {
        if (activeOnStart) Activate();
        else Play(idleState);
    }
    
    
    public void Activate()
    {
        if (state == State.Caught) return;
        BeginChase();
    }
    
    public void Deactivate()
    {
        state = State.Inactive;
        if (agent.isOnNavMesh) agent.isStopped = true;
        Play(idleState);
    }

    public void SetTarget(Transform newTarget) { target = newTarget; }
    

    private void Update()
    {
        if (state == State.Inactive || state == State.Caught || target == null) return;

        float dt = Time.deltaTime;
        TickLight(dt);

        switch (state)
        {
            case State.Chase:
                UpdateChase(dt);
                break;

            case State.Flinch:
                stateTimer -= dt;
                if (stateTimer <= 0f) BeginFlee();
                break;

            case State.Flee:
                UpdateFlee();
                break;

            case State.Recover:
                stateTimer -= dt;
                if (stateTimer <= 0f) BeginChase();
                break;
        }

        UpdateAnimSpeed();
    }
    

    private void BeginChase()
    {
        state = State.Chase;
        litAccumulated = 0f;
        repathTimer = 0f;

        if (target != null) lastTargetPos = target.position;
        lastTrackTime = Time.time;

        agent.isStopped = false;
        agent.stoppingDistance = spreadAroundTarget ? 0.1f : defaultStoppingDistance;
        agent.speed = crawl ? crawlSpeed : runSpeed;

        Play(crawl ? crawlState : runState);
    }

    private void UpdateChase(float dt)
    {
        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            TrackTargetMotion();
            seen = IsSeenByPlayer();
            if (agent.isOnNavMesh) agent.SetDestination(ChaseDestination());
        }

        Vector3 flat = target.position - transform.position;
        flat.y = 0f;
        float distance = flat.magnitude;

        UpdateSpeed(dt, distance);

        if (distance <= catchDistance) Catch(flat);
    }
    
    private void UpdateSpeed(float dt, float distance)
    {
        if (crawl || !catchUpFromBehind)
        {
            agent.speed = crawl ? crawlSpeed : runSpeed;
            return;
        }

        float desired = seen ? seenSpeed : catchUpSpeed;

        if (distance < slowDownDistance)
        {
            float t = Mathf.InverseLerp(matchDistance, slowDownDistance, distance);
            desired = Mathf.Lerp(closeSpeed, desired, t);
        }

        agent.speed = Mathf.MoveTowards(agent.speed, desired, speedChangeRate * dt);
    }

    private bool IsSeenByPlayer()
    {
        if (viewer == null) return false;

        Vector3 point = lightCheckPoint != null ? lightCheckPoint.position : transform.position + Vector3.up;
        Vector3 toMonster = point - viewer.position;
        if (toMonster.magnitude > noticeDistance) return false;
        if (Vector3.Angle(viewer.forward, toMonster) > viewAngle * 0.5f) return false;

        if (Physics.Linecast(viewer.position, point, out RaycastHit hit, sightBlockers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform)) return false;
        }
        return true;
    }

    private void BeginFlinch()
    {
        state = State.Flinch;
        stateTimer = flinchTime;
        if (agent.isOnNavMesh) agent.isStopped = true;

        if (!string.IsNullOrEmpty(flinchState) && flinchTime > 0f) Play(flinchState);
        else BeginFlee();
    }

    private void BeginFlee()
    {
        state = State.Flee;
        agent.isStopped = false;
        agent.stoppingDistance = 0.2f;
        agent.speed = fleeSpeed;

        Vector3 home = homePoint != null ? homePoint.position : homePosition;
        if (agent.isOnNavMesh) agent.SetDestination(home);

        Play(crawl ? crawlState : runState);
    }

    private void UpdateFlee()
    {
        if (agent.pathPending) return;

        if (agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            state = State.Recover;
            stateTimer = recoverTime;
            agent.isStopped = true;
            Play(idleState);
        }
    }

    private void Catch(Vector3 flatDirection)
    {
        state = State.Caught;
        if (agent.isOnNavMesh) agent.isStopped = true;

        if (flatDirection.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(flatDirection.normalized);

        Play(attackState);
        onCaught.Invoke();
    }
    
    private Vector3 ChaseDestination()
    {
        hasAmbushPoint = false;

        if (ambush && TryGetAmbushPoint(out Vector3 ahead))
        {
            ambushPoint = ahead;
            hasAmbushPoint = true;
            return ahead;
        }

        if (!spreadAroundTarget) return target.position;

        Vector3 offset = Quaternion.Euler(0f, approachAngle, 0f) * Vector3.forward * (catchDistance * 0.6f);
        Vector3 wanted = target.position + offset;

        return NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
            ? hit.position
            : target.position;
    }
    
    private void TrackTargetMotion()
    {
        float dt = Mathf.Max(Time.time - lastTrackTime, 0.0001f);
        lastTrackTime = Time.time;

        Vector3 delta = target.position - lastTargetPos;
        delta.y = 0f;
        lastTargetPos = target.position;

        Vector3 dir;
        if (delta.magnitude / dt > 0.3f)
        {
            dir = delta.normalized;               
        }
        else
        {
            dir = target.forward;                 
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : targetMoveDir;
        }

        Vector3 blended = Vector3.Slerp(targetMoveDir, dir, 0.4f);
        targetMoveDir = blended.sqrMagnitude > 0.01f ? blended.normalized : dir;
    }
    
    private bool TryGetAmbushPoint(out Vector3 point)
    {
        point = default;

        Vector3 flatToTarget = target.position - transform.position;
        flatToTarget.y = 0f;
        if (flatToTarget.magnitude <= ambushDisableDistance) return false;
        
        if (!NavMesh.SamplePosition(target.position, out NavMeshHit startHit, 2f, NavMesh.AllAreas)) return false;

        Vector3 start = startHit.position;
        Vector3 end = start + targetMoveDir * ambushDistance;
        
        if (NavMesh.Raycast(start, end, out NavMeshHit edge, NavMesh.AllAreas)) end = edge.position;

        if (Vector3.Distance(start, end) < 2f) return false;   

        if (!NavMesh.SamplePosition(end, out NavMeshHit snapped, 2f, NavMesh.AllAreas)) return false;

        
        if (Vector3.Distance(transform.position, snapped.position) <= ambushArriveDistance) return false;

        point = snapped.position;
        return true;
    }

    

    private void TickLight(float dt)
    {
        lightTimer -= dt;
        if (lightTimer > 0f) return;
        lightTimer = lightCheckInterval;

        bool lit = IsLit();

        switch (state)
        {
            case State.Chase:
                litAccumulated = lit ? litAccumulated + lightCheckInterval : 0f;
                if (litAccumulated >= litTimeToFlee) BeginFlinch();
                break;

            case State.Recover:
                if (lit) stateTimer = recoverTime;
                break;
        }
    }

    private bool IsLit()
    {
        Vector3 point = lightCheckPoint != null ? lightCheckPoint.position : transform.position + Vector3.up;

        foreach (PlayerLight source in PlayerLight.Active)
        {
            if (source != null && source.Illuminates(point, transform)) return true;
        }
        return false;
    }

    

    private void Play(string stateName)
    {
        if (string.IsNullOrEmpty(stateName) || stateName == currentAnim) return;

        currentAnim = stateName;
        UpdateGait(stateName);

        if (animator == null) return;
        if (stateName != runState && stateName != crawlState) animator.speed = 1f;   
        animator.CrossFadeInFixedTime(stateName, animFade);
    }

    
    private void UpdateAnimSpeed()
    {
        if (animator == null) return;
        if (currentAnim != runState && currentAnim != crawlState) return;

        float natural = currentAnim == crawlState ? crawlAnimNaturalSpeed : runAnimNaturalSpeed;
        if (natural <= 0.01f) return;

        animator.speed = Mathf.Clamp(agent.velocity.magnitude / natural, 0.5f, 1.8f);
    }

    private void UpdateGait(string stateName)
    {
        if (monsterAudio == null) return;

        if (stateName == runState) monsterAudio.SetGait(MonsterAudio.Gait.Run);
        else if (stateName == crawlState) monsterAudio.SetGait(MonsterAudio.Gait.Crawl);
        else monsterAudio.SetGait(MonsterAudio.Gait.Idle);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, catchDistance);

        if (Application.isPlaying && hasAmbushPoint)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(ambushPoint, 0.5f);
            Gizmos.DrawLine(transform.position, ambushPoint);
        }
    }
}
