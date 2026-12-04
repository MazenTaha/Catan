using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Catnight
{
    /// <summary>Loops one generic clip on a model (a horse idling by the barn), with no controller asset.</summary>
    public sealed class ClipLoop : MonoBehaviour
    {
        private PlayableGraph graph;

        public void Play(AnimationClip clip, float startTime)
        {
            var animator = GetComponent<Animator>() ?? gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            graph = PlayableGraph.Create(name + " loop");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false);
            playable.SetTime(startTime);
            AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(playable);
            graph.Play();
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
