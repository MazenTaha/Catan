using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Catnight
{
    internal sealed class CoastGait : IDisposable
    {
        private PlayableGraph graph;
        private readonly AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] clips;

        public CoastGait(GameObject model, string hero, string[] names)
        {
            var sources = names.Select(name =>
                Resources.LoadAll<AnimationClip>($"Generated/Heroes/{hero}/{hero}_{name}")
                    .FirstOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                ?? throw new InvalidOperationException($"The {hero} {name} animation must be staged.")).ToArray();
            var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(hero + " coastal motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, sources.Length);
            clips = new AnimationClipPlayable[sources.Length];
            var output = AnimationPlayableOutput.Create(graph, hero, animator);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < sources.Length; i++)
            {
                clips[i] = AnimationClipPlayable.Create(graph, sources[i]);
                clips[i].SetApplyFootIK(false);
                graph.Connect(clips[i], 0, mixer, i);
                mixer.SetInputWeight(i, i == 0 ? 1 : 0);
            }
            graph.Play();
            graph.Evaluate(0);
        }

        public void Pose(int active, float speed, float dt, bool immediate = false)
        {
            float blend = immediate ? 1 : 1 - Mathf.Exp(-16f * dt);
            for (int i = 0; i < clips.Length; i++)
                mixer.SetInputWeight(i, Mathf.Lerp(mixer.GetInputWeight(i), i == active ? 1 : 0, blend));
            clips[active].SetSpeed(speed);
            graph.Evaluate(dt);
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
