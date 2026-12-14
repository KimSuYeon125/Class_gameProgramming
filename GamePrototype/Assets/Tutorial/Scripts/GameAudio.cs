using System.Collections.Generic;
using UnityEngine;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        readonly Dictionary<string, AudioClip> gameAudio = new();
        AudioSource musicA, musicB, effects;
        string playingMusic;
        float musicTarget, footstepDistance, fadeInLevel, fadeOutLevel;

        void InitializeGameAudio()
        {
            musicA = MakeAudioSource(true);
            musicB = MakeAudioSource(true);
            effects = MakeAudioSource(false);
        }

        AudioSource MakeAudioSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : .72f;
            return source;
        }

        AudioClip LoadGameAudio(string path)
        {
            if (!gameAudio.TryGetValue(path, out var clip))
            {
                clip = Resources.Load<AudioClip>("Sound/" + path);
                gameAudio.Add(path, clip);
            }
            return clip;
        }

        void Music(string name, float volume = .33f)
        {
            if (playingMusic == name) { musicTarget = volume; return; }
            var clip = LoadGameAudio("Music/" + name);
            if (clip == null) return;
            (musicA, musicB) = (musicB, musicA);
            fadeOutLevel = fadeInLevel;
            fadeInLevel = 0f;
            musicA.Stop();
            musicA.clip = clip;
            musicA.volume = 0f;
            musicA.Play();
            playingMusic = name;
            musicTarget = volume;
        }

        void UpdateGameAudio()
        {
            float step = Time.unscaledDeltaTime * .38f;
            fadeInLevel = Mathf.MoveTowards(fadeInLevel, musicTarget, step);
            musicA.volume = fadeInLevel * titleMusicVolume;
            if (!musicB.isPlaying) return;
            fadeOutLevel = Mathf.MoveTowards(fadeOutLevel, 0f, step);
            musicB.volume = fadeOutLevel * titleMusicVolume;
            if (fadeOutLevel <= 0f) musicB.Stop();
        }

        void ExplorationMusic(int currentRoom)
        {
            if (currentRoom == 6) Music("Library");
            else if (currentRoom == 10) Music("CoreAmbient", .38f);
            else if (currentRoom >= 7) Music("DungeonDeep");
            else if (currentRoom >= 1) Music("DungeonEarly");
            else Music("Library");
        }

        void BattleMusic() =>
            Music(room == 5 ? "Erven" : room == 10 ? "Chaos" : "Battle", room == 10 ? .29f : .35f);

        void Sound(string name, float volume = .75f)
        {
            var clip = LoadGameAudio("SFX/" + name);
            if (clip != null) effects.PlayOneShot(clip, volume * titleEffectsVolume);
        }

        void PlayFootstep(float distance)
        {
            if (distance <= .001f) return;
            footstepDistance += distance;
            float stride = running ? 94f : 77f;
            if (footstepDistance < stride) return;
            footstepDistance %= stride;
            Sound("Step", running ? .36f : .25f);
        }
    }
}
