using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterStalker : MonoBehaviour
{
    private enum State { Inactive, Stalk, StandUp, Standing, Flee, ToCrawl, Hunt, Caught }
    private enum AfterStandUp { Stand, Hunt }

    public static readonly List<MonsterStalker> All = new List<MonsterStalker>();

    [Header("Цель")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform viewer;
    [SerializeField] private bool activeOnStart = true;

    [Header("Подкрадывание (ползком)")]
    [SerializeField] private float crawlSpeed = 1.3f;
    [SerializeField] private float followDistance = 5f;
    [SerializeField] private float crowdSpacing = 1.5f;
    [SerializeField] private float repathInterval = 0.25f;

    [Header("Игрок обернулся")]
    [SerializeField] private float viewAngle = 70f;
    [SerializeField] private float noticeDistance = 20f;
    [SerializeField] private float noticeTime = 0.2f;
    [SerializeField] private float groupAlertRadius = 15f;
    [SerializeField] private LayerMask sightBlockers = ~0;
    [SerializeField] private float standUpTime = 1f;
    [SerializeField] private float lookAwayTime = 1.5f;
    [SerializeField] private UnityEvent onSurpriseStand;

    [Header("Свет и испуг")]
    [SerializeField] private Transform lightCheckPoint;
    [SerializeField] private float fleeDistance = 6f;
    [SerializeField] private float panicDistance = 1.5f;
    [SerializeField] private float fleeRunDistance = 12f;
    [SerializeField] private float fleeMaxTime = 5f;
    [SerializeField] private float toCrawlTime = 1f;

    [Header("Погас свет: охота")]
    [SerializeField] private bool requireLightFirst = true;
    [SerializeField] private float lightOutDelay = 0.4f;
    [SerializeField] private float runSpeed = 5.5f;
    [SerializeField] private float catchDistance = 1.4f;
    [SerializeField] private bool spreadAroundTarget = true;
    [SerializeField] private UnityEvent onCaught;

    [Header("Анимации (имена состояний в Animator Controller)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string crawlIdleState = "CrawlIdle";   // do_idle
    [SerializeField] private string crawlState = "Crawl";           // do_moving
    [SerializeField] private string standUpState = "StandUp";       // do_to_st
    [SerializeField] private string standState = "Stand";           // st_idle_battle
    [SerializeField] private string toCrawlState = "ToCrawl";       // st_to_do
    [SerializeField] private string runState = "Run";               // st_run
    [SerializeField] private string attackState = "Attack";         // st_attack1
    [SerializeField] private float animFade = 0.15f;

    [Header("Анимация под скорость")]
    [SerializeField] private float runAnimNaturalSpeed = 5.5f;
    [SerializeField] private float crawlAnimNaturalSpeed = 1.3f;

    [Header("Звук")]
    [SerializeField] private MonsterAudio monsterAudio;

    private const float TickInterval = 0.1f;

    private NavMeshAgent agent;
    private State state = State.Inactive;
    private AfterStandUp afterStandUp = AfterStandUp.Stand;
    private Vector3 homePosition;
    private float defaultStoppingDistance;
    private float approachAngle;
    private string currentAnim;

 
    private float tickTimer;
    private float distance;
    private bool seen;
    private bool lit;
    private float seenTimer;
    private float unseenTimer;
    private Vector3 lastPlayerPos;
    private Vector3 behindDir;


    private float repathTimer;
    private float stateTimer;
    private float lightOutTimer;
    private bool hadLight;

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
        if (viewer == null && Camera.main != null) viewer = Camera.main.transform;

        homePosition = transform.position;
        defaultStoppingDistance = Mathf.Max(0.1f, catchDistance * 0.8f);
        agent.angularSpeed = Mathf.Max(agent.angularSpeed, 360f);
        agent.avoidancePriority = Random.Range(30, 70);   
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        approachAngle = Random.Range(0f, 360f);
        if (monsterAudio == null) monsterAudio = GetComponent<MonsterAudio>();
    }

    private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    private void OnDisable() { All.Remove(this); }

    private void Start()
    {
        if (target != null)
        {
            lastPlayerPos = target.position;
            behindDir = FlatDirection(transform.position - target.position, Vector3.back);
        }

        if (activeOnStart) Activate();
        else Play(crawlIdleState);
    }
    
    public void Activate()
    {
        if (state == State.Caught || target == null) return;
        BeginStalk();
    }
    
    public void Deactivate()
    {
        state = State.Inactive;
        if (agent.isOnNavMesh) agent.isStopped = true;
        Play(crawlIdleState);
    }

    public void SetTarget(Transform newTarget) { target = newTarget; }
    

    private void Update()
    {
        if (state == State.Inactive || state == State.Caught || target == null) return;

        float dt = Time.deltaTime;

        tickTimer -= dt;
        if (tickTimer <= 0f)
        {
            tickTimer = TickInterval;
            Sense();
        }

        CheckLightOut(dt);

        switch (state)
        {
            case State.Stalk: UpdateStalk(dt); break;
            case State.StandUp: UpdateStandUp(dt); break;
            case State.Standing: UpdateStanding(dt); break;
            case State.Flee: UpdateFlee(dt); break;
            case State.ToCrawl: UpdateToCrawl(dt); break;
            case State.Hunt: UpdateHunt(dt); break;
        }

        UpdateAnimSpeed();
    }
    

    private void Sense()
    {
        Vector3 flat = target.position - transform.position;
        flat.y = 0f;
        distance = flat.magnitude;
        
        Vector3 delta = target.position - lastPlayerPos;
        delta.y = 0f;
        lastPlayerPos = target.position;
        if (delta.magnitude / TickInterval > 0.5f)
        {
            Vector3 newBehind = -delta.normalized;
            Vector3 blended = Vector3.Slerp(behindDir, newBehind, 0.5f);
            behindDir = blended.sqrMagnitude > 0.01f ? blended.normalized : newBehind;
        }

        seen = IsSeenByPlayer();
        lit = IsLit();

        seenTimer = seen ? seenTimer + TickInterval : 0f;
        unseenTimer = seen ? 0f : unseenTimer + TickInterval;
    }

    private Vector3 BodyPoint()
    {
        return lightCheckPoint != null ? lightCheckPoint.position : transform.position + Vector3.up * 0.6f;
    }

    private bool IsSeenByPlayer()
    {
        if (viewer == null) return false;

        Vector3 point = BodyPoint();
        Vector3 toMonster = point - viewer.position;
        if (toMonster.magnitude > noticeDistance) return false;
        if (Vector3.Angle(viewer.forward, toMonster) > viewAngle * 0.5f) return false;

        if (Physics.Linecast(viewer.position, point, out RaycastHit hit, sightBlockers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform)) return false;
        }
        return true;
    }

    private bool IsLit()
    {
        Vector3 point = BodyPoint();
        foreach (PlayerLight source in PlayerLight.Active)
        {
            if (source != null && source.Illuminates(point, transform)) return true;
        }
        return false;
    }

    private void CheckLightOut(float dt)
    {
        if (state == State.Hunt) return;

        if (PlayerLight.AnyOn())
        {
            hadLight = true;
            lightOutTimer = 0f;
            return;
        }

        if (requireLightFirst && !hadLight) return;

        lightOutTimer += dt;
        if (lightOutTimer >= lightOutDelay) TriggerHunt();
    }

    private bool ShouldFlee()
    {
        if (lit && distance <= fleeDistance) return true;
        if (panicDistance > 0f && distance <= panicDistance) return true;
        return false;
    }
    

    private void BeginStalk()
    {
        state = State.Stalk;
        repathTimer = 0f;
        seenTimer = 0f;

        agent.isStopped = false;
        agent.speed = crawlSpeed;
        agent.stoppingDistance = 0.3f;
        Play(crawlIdleState);
    }

    private void UpdateStalk(float dt)
    {
        if (seenTimer >= noticeTime)
        {
            AlertGroup();
            return;
        }

        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            Vector3 slot = SlotPosition();
            if (NavMesh.SamplePosition(slot, out NavMeshHit hit, 3f, NavMesh.AllAreas) && agent.isOnNavMesh)
                agent.SetDestination(hit.position);
        }

        bool moving = agent.velocity.sqrMagnitude > 0.04f;
        Play(moving ? crawlState : crawlIdleState);
        if (!moving) FaceTarget(dt);
    }
    
    private Vector3 SlotPosition()
    {
        int index = 0;
        foreach (MonsterStalker m in All)
        {
            if (m == this) break;
            if (m.state == State.Stalk || m.state == State.ToCrawl || m.state == State.Standing || m.state == State.StandUp)
                index++;
        }

        int row = index / 3;
        int col = index % 3 - 1;      // -1, 0, 1

        Vector3 right = Vector3.Cross(Vector3.up, behindDir);
        return target.position
               + behindDir * (followDistance + row * crowdSpacing)
               + right * (col * crowdSpacing);
    }

    private void AlertGroup()
    {
        foreach (MonsterStalker m in All)
        {
            if (m == null || m.target == null) continue;
            bool crawlLike = m.state == State.Stalk || m.state == State.ToCrawl;
            if (!crawlLike) continue;

            float d = Vector3.Distance(
                new Vector3(m.transform.position.x, 0f, m.transform.position.z),
                new Vector3(transform.position.x, 0f, transform.position.z));

            if (m == this || d <= groupAlertRadius)
                m.BeginStandUp(AfterStandUp.Stand);
        }
    }
    

    private void BeginStandUp(AfterStandUp next)
    {
        if (state == State.StandUp)
        {
            if (next == AfterStandUp.Hunt) afterStandUp = AfterStandUp.Hunt;
            return;
        }

        state = State.StandUp;
        afterStandUp = next;
        stateTimer = standUpTime;
        if (agent.isOnNavMesh) agent.isStopped = true;

        Play(standUpState);
        if (monsterAudio != null) monsterAudio.PlayStandUp();
        if (next == AfterStandUp.Stand) onSurpriseStand.Invoke();
    }

    private void UpdateStandUp(float dt)
    {
        FaceTarget(dt);
        stateTimer -= dt;
        if (stateTimer > 0f) return;

        if (afterStandUp == AfterStandUp.Hunt) BeginHunt();
        else BeginStanding();
    }

    private void BeginStanding()
    {
        state = State.Standing;
        unseenTimer = 0f;
        Play(standState);
    }

    private void UpdateStanding(float dt)
    {
        FaceTarget(dt);

        if (ShouldFlee())
        {
            BeginFlee();
            return;
        }
        
        if (unseenTimer >= lookAwayTime) BeginToCrawl();
    }

    private void BeginFlee()
    {
        state = State.Flee;
        stateTimer = fleeMaxTime;

        agent.isStopped = false;
        agent.speed = runSpeed;
        agent.stoppingDistance = 0.2f;

        Vector3 away = FlatDirection(transform.position - target.position, -target.forward);
        away = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f) * away;   
        Vector3 destination = transform.position + away * fleeRunDistance;

        if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 6f, NavMesh.AllAreas))
            destination = hit.position;
        else
            destination = homePosition;

        if (agent.isOnNavMesh) agent.SetDestination(destination);
        Play(runState);
    }

    private void UpdateFlee(float dt)
    {
        stateTimer -= dt;
        bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;
        if (arrived || stateTimer <= 0f) BeginToCrawl();
    }

    private void BeginToCrawl()
    {
        state = State.ToCrawl;
        stateTimer = toCrawlTime;
        if (agent.isOnNavMesh) agent.isStopped = true;
        Play(toCrawlState);
    }

    private void UpdateToCrawl(float dt)
    {
        FaceTarget(dt);
        if (seenTimer >= noticeTime)
        {
            AlertGroup();
            return;
        }

        stateTimer -= dt;
        if (stateTimer <= 0f) BeginStalk();
    }
    

    private void TriggerHunt()
    {
        switch (state)
        {
            case State.Stalk:
            case State.ToCrawl:
                BeginStandUp(AfterStandUp.Hunt);
                break;
            case State.StandUp:
                afterStandUp = AfterStandUp.Hunt;
                break;
            case State.Standing:
            case State.Flee:
                BeginHunt();
                break;
        }
    }

    private void BeginHunt()
    {
        state = State.Hunt;
        repathTimer = 0f;

        agent.isStopped = false;
        agent.speed = runSpeed;
        agent.stoppingDistance = spreadAroundTarget ? 0.1f : defaultStoppingDistance;
        Play(runState);
    }

    private void UpdateHunt(float dt)
    {
        if (lit && distance <= fleeDistance && PlayerLight.AnyOn())
        {
            BeginFlee();
            return;
        }

        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            if (agent.isOnNavMesh) agent.SetDestination(HuntDestination());
        }

        Vector3 flat = target.position - transform.position;
        flat.y = 0f;
        if (flat.magnitude <= catchDistance) Catch(flat);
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

    private Vector3 HuntDestination()
    {
        if (!spreadAroundTarget) return target.position;

        Vector3 offset = Quaternion.Euler(0f, approachAngle, 0f) * Vector3.forward * (catchDistance * 0.6f);
        Vector3 wanted = target.position + offset;

        return NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
            ? hit.position
            : target.position;
    }

    // ---------- Служебное ----------

    private void FaceTarget(float dt)
    {
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        Quaternion look = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 360f * dt);
    }

    private static Vector3 FlatDirection(Vector3 v, Vector3 fallback)
    {
        v.y = 0f;
        if (v.sqrMagnitude > 0.001f) return v.normalized;

        fallback.y = 0f;
        return fallback.sqrMagnitude > 0.001f ? fallback.normalized : Vector3.back;
    }

    private void Play(string stateName)
    {
        if (string.IsNullOrEmpty(stateName) || stateName == currentAnim) return;

        currentAnim = stateName;
        UpdateGait(stateName);

        if (animator == null) return;
        if (stateName != runState && stateName != crawlState) animator.speed = 1f;   // не бег и не ползание: обычная скорость
        animator.CrossFadeInFixedTime(stateName, animFade);
    }

    /// <summary>Скорость анимации подгоняется под реальную скорость монстра, чтобы ноги не скользили.</summary>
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
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, fleeDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, catchDistance);
    }
}
