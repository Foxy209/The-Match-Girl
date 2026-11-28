using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>Клип на дорожке субтитров: пока он идёт, текст на экране.</summary>
[Serializable]
public class SubtitleClip : PlayableAsset, ITimelineClipAsset
{
    [TextArea(2, 4)]
    public string text = "...";

    public ClipCaps clipCaps => ClipCaps.None;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<SubtitleBehaviour>.Create(graph);
        playable.GetBehaviour().text = text;
        return playable;
    }
}

[Serializable]
public class SubtitleBehaviour : PlayableBehaviour
{
    public string text;
}
