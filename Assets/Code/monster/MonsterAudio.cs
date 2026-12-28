using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent))]
public class MonsterAudio : MonoBehaviour
{
    public enum Gait { Idle, Crawl, Run }

    [Header("Шаги (слышно издалека)")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float runStride = 2.2f;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 1f;

    [Header("Шаги при ползании (необязательно)")]
    [SerializeField] private AudioClip[] crawlClips;
    [SerializeField] private float crawlStride = 0.9f;
    [SerializeField, Range(0f, 1f)] private float crawlVolume = 0.6f;

    [Header("Голос монстра (слышно ближе шагов)")]
    [SerializeField] private AudioSource voiceLoopSource;
    [SerializeField] private AudioClip runLoopClip;
    [SerializeField, Range(0f, 1f)] private float voiceVolume = 1f;
    [SerializeField] private float voiceFadeSpeed = 4f;

    [Header("Вставание (одноразовый звук)")]
    [SerializeField] private AudioSource oneShotSource;
    [SerializeField] private AudioClip standUpClip;
    [SerializeField, Range(0f, 1f)] private float standUpVolume = 1f;

    [Header("Вариации")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);

    private NavMeshAgent agent;
    private Gait gait = Gait.Idle;
    private float stepDistance;
    private AudioClip lastStep;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (voiceLoopSource != null)
        {
            voiceLoopSource.loop = true;
            voiceLoopSource.playOnAwake = false;
            voiceLoopSource.volume = 0f;
            if (runLoopClip != null) voiceLoopSource.clip = runLoopClip;
        }
    }

    private void Update()
    {
        UpdateFootsteps(Time.deltaTime);
        UpdateVoiceLoop(Time.deltaTime);
    }
    

    public void SetGait(Gait newGait)
    {
        if (gait == newGait) return;
        gait = newGait;
        stepDistance = 0f;
    }

    public void PlayStandUp()
    {
        if (oneShotSource == null || standUpClip == null) return;

        oneShotSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        oneShotSource.PlayOneShot(standUpClip, standUpVolume);
    }
    

    private void UpdateFootsteps(float dt)
    {
        if (footstepSource == null || gait == Gait.Idle) return;

        Vector3 v = agent.velocity;
        v.y = 0f;
        float speed = v.magnitude;
        if (speed < 0.3f)
        {
            stepDistance = 0f;
            return;
        }

        AudioClip[] clips = gait == Gait.Run ? footstepClips : crawlClips;
        if (clips == null || clips.Length == 0) return;

        float stride = gait == Gait.Run ? runStride : crawlStride;
        stepDistance += speed * dt;

        if (stepDistance >= stride)
        {
            stepDistance -= stride;
            PlayStep(clips, gait == Gait.Run ? footstepVolume : crawlVolume);
        }
    }

    private void PlayStep(AudioClip[] clips, float volume)
    {
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clips.Length > 1 && clip == lastStep)
            clip = clips[(System.Array.IndexOf(clips, clip) + 1) % clips.Length];
        lastStep = clip;

        footstepSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        footstepSource.PlayOneShot(clip, volume);
    }
    

    private void UpdateVoiceLoop(float dt)
    {
        if (voiceLoopSource == null || voiceLoopSource.clip == null) return;

        float target = gait == Gait.Run ? voiceVolume : 0f;
        voiceLoopSource.volume = Mathf.MoveTowards(voiceLoopSource.volume, target, voiceFadeSpeed * dt);

        if (target > 0f && !voiceLoopSource.isPlaying) voiceLoopSource.Play();
        else if (target <= 0f && voiceLoopSource.isPlaying && voiceLoopSource.volume <= 0.001f) voiceLoopSource.Stop();
    }
}
