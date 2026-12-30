using System.Threading.Tasks;
using UnityEngine;

namespace Pivot.Game
{
    /// <summary>Quiet, tactile feedback. Sound and music have separate switches, and nothing in the game needs either.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] GameManager _game;
        AudioSource _effects, _music;
        AudioClip[] _place;
        AudioClip _erase, _mark, _link, _done, _tap;
        Task<float[]> _tune;
        public bool MusicReady => _music != null && _music.clip != null;

        void Start()
        {
            _effects = GetComponent<AudioSource>(); _effects.playOnAwake = false;
            _music = gameObject.AddComponent<AudioSource>(); _music.loop = true; _music.playOnAwake = false;
            _place = new AudioClip[_game.Rules.MaxValue];
            for (int i = 0; i < _place.Length; i++) _place[i] = Clip("Place " + (i + 1), SoundSynth.Tap(300 + 45 * i, 0.16f, 0.8f));
            _erase = Clip("Erase", SoundSynth.Tap(205, 0.14f, 0.6f));
            _mark = Clip("Mark", SoundSynth.Tap(620, 0.07f, 0.35f));
            _tap = Clip("Tap", SoundSynth.Tap(440, 0.06f, 0.25f));
            _link = Clip("Links complete", SoundSynth.Bells(new[] { 659.3f }, 0, 0.45f, 0.22f));
            _done = Clip("Solved", SoundSynth.Bells(new[] { 392f, 493.9f, 587.3f, 784f }, 0.11f, 1.6f, 0.2f));
#if UNITY_WEBGL && !UNITY_EDITOR
            _tune = Task.FromResult(SoundSynth.Music());
#else
            _tune = Task.Run(SoundSynth.Music);
#endif
            _game.Placed += c => Play(_place[_game.Session.Cells[c] - 1]);
            _game.Erased += c => Play(_erase);
            _game.Marked += c => Play(_mark);
            _game.Satisfied += c => Play(_link);
            _game.Solved += r => Play(_done);
        }

        void Update()
        {
            if (_tune != null && _tune.IsCompleted)
            {
                float[] data = _tune.Result; _tune = null;
                _music.clip = AudioClip.Create("Music", data.Length, 1, SoundSynth.MusicRate, false);
                _music.clip.SetData(data, 0);
            }
            if (_music.clip == null) return;
            // Music fades instead of cutting.
            float target = _game.Profile.Settings.Music ? _game.Config.MusicVolume : 0;
            _music.volume = Mathf.MoveTowards(_music.volume, target, Time.unscaledDeltaTime * 0.2f);
            if (target > 0 && !_music.isPlaying) { _music.volume = 0; _music.Play(); }
            else if (target <= 0 && _music.volume <= 0 && _music.isPlaying) _music.Pause();
        }

        /// <summary>For numbers entered in the tutorial.</summary>
        public void Feedback(bool right) { Play(_place[1]); if (right) Play(_link); }
        public void Finish() => Play(_done);
        public void Tap() => Play(_tap);
        void Play(AudioClip clip) { if (_game.Profile.Settings.Sound && clip != null) _effects.PlayOneShot(clip, _game.Config.EffectVolume); }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
