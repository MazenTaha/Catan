using UnityEngine;

namespace Catnight
{
    internal sealed class CoastSound : MonoBehaviour
    {
        private AudioSource steps, shore;
        private AudioClip footfall, hoofbeat, surf;
        private float distance;
        private int beat;

        public void Initialize()
        {
            steps = gameObject.AddComponent<AudioSource>();
            steps.playOnAwake = false;
            shore = gameObject.AddComponent<AudioSource>();
            shore.playOnAwake = false;
            shore.loop = true;
            footfall = Create("Boot on earth", .14f, false, false);
            hoofbeat = Create("Hoof on earth", .16f, true, false);
            surf = Create("Coastal surf", 8, false, true);
            shore.clip = surf;
            shore.volume = 0;
            shore.Play();
        }

        public void Step(float metres, bool mounted)
        {
            distance += metres;
            float interval = mounted ? .73f : .61f;
            if (distance < interval) return;
            distance %= interval;
            steps.pitch = 1 + (beat++ % 5 - 2) * .042f;
            steps.PlayOneShot(mounted ? hoofbeat : footfall, mounted ? .23f : .14f);
        }

        private void Update()
        {
            if (shore == null) return;
            var at = transform.position;
            float proximity = 1 - Mathf.Clamp01(CoastalTrail.ShoreDistance(at.x, at.z) / 25);
            shore.volume = Mathf.MoveTowards(shore.volume, Mathf.Lerp(.07f, .22f, proximity), Time.deltaTime);
        }

        private static AudioClip Create(string name, float duration, bool hoof, bool loop)
        {
            const int sampleRate = 22050;
            var samples = new float[Mathf.RoundToInt(duration * sampleRate)];
            var random = new System.Random(152);
            float low = 0, slower = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float noise = (float)random.NextDouble() * 2 - 1;
                low = Mathf.Lerp(low, noise, loop ? .047f : .26f);
                slower = Mathf.Lerp(slower, low, .017f);
                float edge = Mathf.Clamp01(t / .018f) * Mathf.Clamp01((duration - t) / .040f);
                if (loop)
                {
                    float swell = .48f + .30f * Mathf.Sin(t * Mathf.PI) + .15f * Mathf.Sin(t * .75f * Mathf.PI);
                    samples[i] = ((low - slower) * .42f + slower * .75f) * swell * edge;
                }
                else
                {
                    float impact = Mathf.Sin(t * (hoof ? 670 : 420)) * Mathf.Exp(-t * 42);
                    samples[i] = (low * Mathf.Exp(-t * 20) + impact * (hoof ? .63f : .30f)) * edge;
                }
            }
            var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            Destroy(footfall);
            Destroy(hoofbeat);
            Destroy(surf);
        }
    }
}
