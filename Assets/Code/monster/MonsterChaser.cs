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

    [Header("Анимации")]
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
    }

   

    private void BeginChase()
    {
        state = State.Chase;
        litAccumulated = 0f;
        repathTimer = 0f;

        agent.isStopped = false;
        agent.stoppingDistance = defaultStoppingDistance;
        agent.speed = crawl ? crawlSpeed : runSpeed;

        Play(crawl ? crawlState : runState);
    }

    private void UpdateChase(float dt)
    {
        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            if (agent.isOnNavMesh) agent.SetDestination(target.position);
        }

        Vector3 flat = target.position - transform.position;
        flat.y = 0f;
        if (flat.magnitude <= catchDistance) Catch(flat);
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
        if (animator == null || string.IsNullOrEmpty(stateName) || stateName == currentAnim) return;

        currentAnim = stateName;
        animator.CrossFadeInFixedTime(stateName, animFade);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, catchDistance);
    }
}
