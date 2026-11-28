using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>Дорожка субтитров. В поле привязки (Binding) перетаскивается объект с SubtitleUI.</summary>
[TrackColor(1f, 0.72f, 0.2f)]
[TrackClipType(typeof(SubtitleClip))]
[TrackBindingType(typeof(SubtitleUI))]
public class SubtitleTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return ScriptPlayable<SubtitleMixerBehaviour>.Create(graph, inputCount);
    }
}

public class SubtitleMixerBehaviour : PlayableBehaviour
{
    private SubtitleUI ui;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        ui = playerData as SubtitleUI;
        if (ui == null) return;

        string current = null;
        float bestWeight = 0f;

        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            float weight = playable.GetInputWeight(i);
            if (weight > bestWeight)
            {
                var input = (ScriptPlayable<SubtitleBehaviour>)playable.GetInput(i);
                current = input.GetBehaviour().text;
                bestWeight = weight;
            }
        }

        if (string.IsNullOrEmpty(current)) ui.Hide();
        else ui.Show(current);
    }

    // Когда Timeline закончился или остановился, текст убираем
    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        if (ui != null) ui.Hide();
    }
}
