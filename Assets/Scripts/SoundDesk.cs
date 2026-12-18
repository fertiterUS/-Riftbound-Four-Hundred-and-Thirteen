using UnityEngine;

namespace Gatekeeper
{
    /// <summary>One desk per scene. Music fades use unscaled time, including in the pause menu.</summary>
    [DisallowMultipleComponent]
    public sealed class SoundDesk : MonoBehaviour
    {
        AudioSource first, second, room, effects, knocks;
        AudioClip spaced;
        #if UNITY_EDITOR || GK_ACCEPTANCE
        public readonly System.Collections.Generic.List<string> Played = new System.Collections.Generic.List<string>();
        public bool SilentEffects => knocks.volume <= 0;
        public bool MusicPlaying => first.isPlaying || second.isPlaying;
        #endif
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
            knocks = NewChannel(false);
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
            knocks.volume = effects.volume = master * Mathf.Clamp01(sfx);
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

        // The existing placeholder is one mono recording, with attacks at 0, .31, .62 seconds.
        // Delay its final attack in memory. No change to the original WAV or its logical binding.
        AudioClip SpacedKnocks()
        {
            if(spaced)return spaced;
            var input=Clip("sfx_lock_iron");
            int hz=input.frequency,channels=input.channels;
            if(input.length<1.30f || input.length>1.34f)return input;
            var samples=new float[input.samples*channels];
            if(!input.GetData(samples,0))return input;
            int gap=Mathf.RoundToInt(.18f*hz),cut=Mathf.RoundToInt(.615f*hz);
            var output=new float[(input.samples+gap)*channels];
            System.Array.Copy(samples,output,cut*channels);
            System.Array.Copy(samples,cut*channels,output,(cut+gap)*channels,(input.samples-cut)*channels);
            int edge=Mathf.RoundToInt(.004f*hz);
            for(int k=0;k<edge;k++)for(int ch=0;ch<channels;ch++)
            {
                output[(cut-1-k)*channels+ch]*=(float)k/edge;
                output[(cut+gap+k)*channels+ch]*=(float)k/edge;
            }
            spaced=AudioClip.Create("sfx_lock_iron",input.samples+gap,channels,hz,false);
            spaced.SetData(output,0);
            return spaced;
        }
        public float PlayKnocks()
        {
            EnsureSources();
            knocks.clip=SpacedKnocks();
            knocks.Play();
            #if UNITY_EDITOR || GK_ACCEPTANCE
            Played.Add("sfx_lock_iron");
            #endif
            return knocks.clip.length;
        }
        public void HoldKnocks(bool pause){if(pause)knocks.Pause();else knocks.UnPause();}
        public void StopKnocks(){if(knocks)knocks.Stop();}
        void OnDestroy(){if(spaced)Destroy(spaced);}

        // Small diegetic UI actions share the effects fader, but are never replayed as plot cues.
        public void HandlePaper(string id,float gain=.52f)
        {
            EnsureSources();
            var clip=Clip(id);
            if(clip)effects.PlayOneShot(clip,gain);
        }

        public void Play(string id)
        {
            EnsureSources();
            var clip = Clip(id);
            if (clip) effects.PlayOneShot(clip);
            #if UNITY_EDITOR || GK_ACCEPTANCE
            if(clip && id.StartsWith("sfx_",System.StringComparison.Ordinal))Played.Add(id);
            #endif
        }
    }
}
