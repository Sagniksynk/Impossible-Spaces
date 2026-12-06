using System.Collections.Generic;
using ImpossibleSpaces.Core;
using ImpossibleSpaces.Player;
using ImpossibleSpaces.Portals;
using ImpossibleSpaces.Puzzles;
using ImpossibleSpaces.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImpossibleSpaces.Audio
{
    internal enum Sfx
    {
        PortalTransfer, PortalHum, RoomTone, Footstep, PickUp, Drop, Throw,
        Plate, Door, BeamLock, BeamLoop, GravityShift, UiClick
    }

    /// <summary>
    /// Plays clips from Resources/Audio by file-name prefix (door.ogg, footstep_1.ogg, ...).
    /// A missing clip is silent; its caption still shows.
    /// </summary>
    internal sealed class AudioDirector : MonoBehaviour
    {
        private static readonly string[] Names =
        {
            "portal_transfer", "portal_hum", "room_tone", "footstep", "pickup", "drop", "throw",
            "plate", "door", "beam_lock", "beam_loop", "gravity_shift", "ui_click"
        };

        private static readonly Dictionary<Sfx, string> Captions = new Dictionary<Sfx, string>
        {
            { Sfx.Plate, "[ pressure plate engages ]" },
            { Sfx.Door, "[ exit door moves ]" },
            { Sfx.BeamLock, "[ receiver locks ]" },
            { Sfx.GravityShift, "[ gravity turns ]" }
        };

        private static AudioDirector _instance;
        private readonly Dictionary<Sfx, List<AudioClip>> _clips = new Dictionary<Sfx, List<AudioClip>>();
        private readonly AudioSource[] _voices = new AudioSource[12];
        private AudioSource _ambience;
        private int _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (_instance != null)
                return;

            _instance = new GameObject(nameof(AudioDirector)).AddComponent<AudioDirector>();
            DontDestroyOnLoad(_instance.gameObject);
        }

        private void Awake()
        {
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Audio"))
            {
                string name = clip.name.ToLowerInvariant();
                for (int i = 0; i < Names.Length; i++)
                {
                    if (!name.StartsWith(Names[i]))
                        continue;

                    if (!_clips.TryGetValue((Sfx)i, out List<AudioClip> list))
                        _clips[(Sfx)i] = list = new List<AudioClip>();
                    list.Add(clip);
                }
            }

            for (int i = 0; i < _voices.Length; i++)
            {
                var voice = new GameObject("Voice " + i).AddComponent<AudioSource>();
                voice.transform.SetParent(transform);
                voice.playOnAwake = false;
                voice.spatialBlend = 0.85f;
                voice.minDistance = 2f;
                voice.maxDistance = 40f;
                _voices[i] = voice;
            }

            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.loop = true;
            _ambience.volume = 0.35f;
            ApplyVolume();
            GameSettings.Changed += ApplyVolume;
            SceneManager.sceneLoaded += OnSceneLoaded;
            PortalTraveller.AnyTransferred += OnTransferred;
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyVolume;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            PortalTraveller.AnyTransferred -= OnTransferred;
        }

        private static void ApplyVolume() => AudioListener.volume = GameSettings.Volume;

        internal static void Play(Sfx sound, Vector3 position, float volume = 1f)
        {
            if (_instance == null)
                return;

            if (Captions.TryGetValue(sound, out string caption) && Hud.Existing != null)
                Hud.Existing.Caption(caption);

            AudioClip clip = _instance.Pick(sound);
            if (clip == null)
                return;

            AudioSource voice = _instance._voices[_instance._next++ % _instance._voices.Length];
            voice.transform.position = position;
            voice.pitch = sound == Sfx.Footstep ? Random.Range(0.92f, 1.08f) : 1f;
            voice.PlayOneShot(clip, volume);
        }

        private AudioClip Pick(Sfx sound)
        {
            return _clips.TryGetValue(sound, out List<AudioClip> list) ? list[Random.Range(0, list.Count)] : null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AudioClip tone = Pick(Sfx.RoomTone);
            if (tone != null && _ambience.clip != tone)
            {
                _ambience.clip = tone;
                _ambience.Play();
            }

            AudioClip hum = Pick(Sfx.PortalHum);
            if (hum != null)
            {
                foreach (PortalTraversal portal in FindObjectsByType<PortalTraversal>(FindObjectsInactive.Exclude))
                    Loop(portal.transform, hum, 0.45f, 9f);
            }

            AudioClip beam = Pick(Sfx.BeamLoop);
            if (beam == null)
                return;

            foreach (BeamEmitter emitter in FindObjectsByType<BeamEmitter>(FindObjectsInactive.Exclude))
                Loop(emitter.transform, beam, 0.4f, 7f);
        }

        private static void Loop(Transform parent, AudioClip clip, float volume, float range)
        {
            var source = new GameObject("Loop").AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.transform.localPosition = Vector3.up * 1.4f;
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = range;
            source.Play();
        }

        private static void OnTransferred(PortalTraveller traveller, PortalTraversal source, PortalTraversal destination)
        {
            bool isPlayer = traveller.TryGetComponent(out FirstPersonController _);
            Play(Sfx.PortalTransfer, traveller.transform.position, isPlayer ? 0.8f : 0.45f);
            if (!isPlayer)
                return;

            Vector3 up = PortalTransformUtility.GetRotationDelta(source.transform, destination.transform) * Vector3.up;
            if (up.y < 0.7f)
                Play(Sfx.GravityShift, traveller.transform.position);
        }
    }
}
