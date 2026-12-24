using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Siren
{
    internal sealed class SirenAudio
    {
        static Stream OpenBank() => typeof(Rig).Assembly.GetManifestResourceStream("Siren.Sounds");

        static SoundBank soundBank;
        static readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
        static readonly System.Random random = new System.Random();
        static int listeners;
        readonly CuePicker picker = new CuePicker(random);
        AudioSource reaction,
            castSource,
            catchSource;
        long castPlayed = -1,
            catchPlayed = -1;
        Cue voiceCue,
            reactionCue;
        int volumeRevision;
        long lastKiss,
            lastCry,
            lastStart;
        internal AudioSource Voice => voice;
        private AudioSource voice;
        private ActionId last;
        bool registered;
        int rockCycle;
        float nextHum;
        bool pendingImpact;

        internal void CreateSources(GameObject actor)
        {
            if (soundBank == null)
            {
                using var stream = OpenBank();
                long bankBytes = stream.Length;
                soundBank = new SoundBank(stream);
                Plugin.Log.LogDebug(
                    $"Sound bank groups={soundBank.Groups.Count} bytes={bankBytes}"
                );
            }
            voice = Source(actor);
            reaction = Source(actor);
            castSource = Source(actor);
            catchSource = Source(actor);
            listeners++;
            registered = true;
        }

        static AudioSource Source(GameObject actor)
        {
            var source = actor.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.minDistance = 7;
            source.maxDistance = 60;
            return source;
        }

        AudioClip Pick(Cue cue)
        {
            cue = SoundBank.SampleGroup(cue, Settings.UnderwaterKiss.Value);
            var group = soundBank.Groups[cue];
            int i = picker.Pick(cue, group.Count);
            var entry = group[i];
            if (clips.TryGetValue(entry.Offset, out var clip) && clip)
                return clip;
            var samples = SoundBank.Decode(OpenBank(), entry);
            clip = AudioClip.Create(
                "Siren " + cue + " " + (i + 1),
                samples.Length,
                1,
                SoundBank.Rate,
                false
            );
            clip.SetData(samples, 0);
            clips[entry.Offset] = clip;
            return clip;
        }

        void Play(AudioSource source, Cue cue, float offset = 0)
        {
            var clip = Pick(cue);
            if (offset >= clip.length)
                return;
            source.Stop();
            source.clip = clip;
            if (source == voice)
                voiceCue = cue;
            else if (source == reaction)
                reactionCue = cue;
            source.volume = Settings.Volume(cue);
            source.time = Mathf.Max(0, offset);
            source.Play();
        }

        internal void UpdateSound(
            ActionId id,
            float age,
            long kiss,
            long cry,
            long actionStart,
            bool netCaught
        )
        {
            if (!reaction)
                return;
            // Apply configuration changes on the Unity thread without restarting the song clock.
            if (volumeRevision != Settings.VolumeRevision)
            {
                volumeRevision = Settings.VolumeRevision;
                if (voice.clip)
                    voice.volume = Settings.Volume(voiceCue);
                if (reaction.clip)
                    reaction.volume = Settings.Volume(reactionCue);
                castSource.volume = Settings.Volume(Cue.NetCast);
                catchSource.volume = Settings.Volume(Cue.NetCatch);
            }
            long now = Plugin.Now;
            if (id == ActionId.Net && castPlayed != actionStart && age >= Rules.NetLaunch * .001f)
            {
                castPlayed = actionStart;
                Play(castSource, Cue.NetCast, age - Rules.NetLaunch * .001f);
            }
            if (id == ActionId.Net && netCaught && catchPlayed != actionStart && age < 2)
            {
                catchPlayed = actionStart;
                Play(catchSource, Cue.NetCatch);
            }
            if (id != last || lastStart != actionStart)
            {
                voice.Stop();
                last = id;
                lastStart = actionStart;
                rockCycle = -1;
                pendingImpact = id == ActionId.Snatch || id == ActionId.Tail;
                switch (id)
                {
                    case ActionId.Wait:
                        nextHum = age + random.Next(2, 6);
                        break;
                    case ActionId.Song:
                        Play(voice, Cue.Song, age);
                        break;
                    case ActionId.Wail:
                        Play(voice, Cue.Wail, age);
                        break;
                    case ActionId.Dive:
                        Play(voice, Cue.Dive, age);
                        break;

                    case ActionId.Death:
                        reaction.Stop();
                        break;
                }
            }
            if (pendingImpact)
            {
                float offset =
                    age
                    - (
                        id == ActionId.Snatch
                            ? Rules.SnatchContact * .001f - .3f
                            : Rules.TailImpact * .001f - .54f
                    );
                if (offset >= 0)
                {
                    Play(voice, id == ActionId.Snatch ? Cue.Snatch : Cue.Tail, offset);
                    pendingImpact = false;
                }
            }
            if (id == ActionId.Death)
                return;
            if (id == ActionId.Rock)
            {
                int cycle = Rules.RockCycle(age);
                if (cycle > rockCycle)
                {
                    rockCycle = cycle;
                    Play(voice, Cue.Rock, age - 2 * cycle);
                }
            }
            if (id == ActionId.Wait && age >= nextHum)
            {
                Play(voice, Cue.Hum);
                nextHum = age + voice.clip.length + random.Next(20, 46);
            }
            if (Rules.Fresh(cry, lastCry, now))
            {
                lastCry = cry;
                Play(reaction, Cue.Cry);
            }
            else if (id == ActionId.Dive && Rules.Fresh(kiss, lastKiss, now))
            {
                lastKiss = kiss;
                if (now - kiss < 650)
                    Play(reaction, Cue.Kiss);
            }
        }

        internal void ReleaseSources()
        {
            if (!registered)
                return;
            if (--listeners != 0)
                return;
            foreach (var clip in clips.Values)
                if (clip)
                    Object.Destroy(clip);
            clips.Clear();
        }
    }
}
