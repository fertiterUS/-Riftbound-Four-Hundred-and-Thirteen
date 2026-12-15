using UnityEngine;

namespace Gatekeeper
{
    /// <summary>One desk per scene. Music fades use unscaled time, including in the pause menu.</summary>
    [DisallowMultipleComponent]
    public sealed class SoundDesk : MonoBehaviour
    {
        AudioSource first, second, room, effects;
        float musicGain = 1f;
        float firstLevel, secondLevel, firstStart, secondStart, firstGoal, secondGoal;
        float duration, elapsed;

        void Awake() => EnsureSources();

        void EnsureSources()
        {
            if (first) return;
            first = NewChannel(true);
            second = NewChannel(true);
            room = NewChannel(true);
            effects = NewChannel(false);
            ApplyMusicGain();
        }

        AudioSource NewChannel(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        public void Mix(float master, float music, float sfx, float ambience=-1f)
        {
            EnsureSources();
            master = Mathf.Clamp01(master);
            musicGain = master * Mathf.Clamp01(music);
            effects.volume = master * Mathf.Clamp01(sfx);
            room.volume = master * Mathf.Clamp01(ambience<0?sfx:ambience);
            ApplyMusicGain();
        }

        void ApplyMusicGain()
        {
            first.volume = firstLevel * musicGain;
            second.volume = secondLevel * musicGain;
        }

        static AudioClip Clip(string id) =>
            string.IsNullOrEmpty(id) ? null : Resources.Load<AudioClip>("Audio/" + id);

        public void Music(string id, float seconds)
        {
            EnsureSources();
            var clip = Clip(id);
            if (!clip && !string.IsNullOrEmpty(id)) return;

            // Resume a fading stem without resetting its playhead. On a third
            // track request, recycle the quieter of the two playing sources.
            AudioSource target = null;
            if (clip)
            {
                if (first.clip == clip) target = first;
                else if (second.clip == clip) target = second;
                else
                {
                    target = firstLevel <= secondLevel ? first : second;
                    target.Stop();
                    target.clip = clip;
                    target.volume = 0f;
                    if (target == first) firstLevel = 0f;
                    else secondLevel = 0f;
                }
                if (!target.isPlaying) target.Play();
            }

            firstGoal = target == first ? 1f : 0f;
            secondGoal = target == second ? 1f : 0f;
            firstStart = firstLevel;
            secondStart = secondLevel;
            elapsed = 0f;
            duration = Mathf.Max(0f, seconds);
            if (duration <= 0f) Fade(1f);
        }

        void Update()
        {
            if (elapsed >= duration) return;
            elapsed += Time.unscaledDeltaTime;
            Fade(Mathf.Clamp01(elapsed / duration));
        }

        void Fade(float t)
        {
            firstLevel = Mathf.SmoothStep(firstStart, firstGoal, t);
            secondLevel = Mathf.SmoothStep(secondStart, secondGoal, t);
            ApplyMusicGain();
            if (t < 1f) return;
            if (firstGoal == 0f) Release(first);
            if (secondGoal == 0f) Release(second);
        }

        static void Release(AudioSource source)
        {
            source.Stop();
            source.clip = null;
        }

        public void Ambience(string id)
        {
            EnsureSources();
            var clip = Clip(id);
            if (room.clip == clip) return;
            Release(room);
            if (!clip) return;
            room.clip = clip;
            room.Play();
        }

        public void Play(string id)
        {
            EnsureSources();
            var clip = Clip(id);
            if (clip) effects.PlayOneShot(clip);
        }
    }
}
