// Royal Candy — procedural audio, all original.
// No audio files are shipped: every sound is a generated tone, and the
// background music is an original cheerful orchestral / xylophone-like
// loop (2-3 minutes, sequenced by coroutine, cross-faded map <-> level,
// ducked under win fanfares). SFX live in a small pool; match pops use a
// pitch ladder (1 + 0.08 * cascade, capped at 1.5).
// Praise ladder (own original Arabic words, NOT the other game's lines):
// رائع! / مذهل! / أسطوري! / ملكي! — text is always shown, and the Voice
// toggle is respected. Music / SFX / Voice volumes are separate and
// persisted in SaveManager.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalCandy
{
    public class AudioManager : MonoBehaviour
    {
        public static readonly string[] PraiseWords = { "رائع!", "مذهل!", "أسطوري!", "ملكي!" };

        private AudioSource _musicSource;
        private AudioSource _musicSourceB;
        private AudioSource _voiceSource;
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
        private int _sfxIndex;
        private Coroutine _musicLoop;
        private Coroutine _duckRoutine;
        private bool _inLevelMusic;
        private float _duckFactor = 1f;

        private void Awake()
        {
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
                if (cam != null) cam.gameObject.AddComponent<AudioListener>();
                else new GameObject("AudioListener").AddComponent<AudioListener>();
            }
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSourceB = gameObject.AddComponent<AudioSource>();
            _voiceSource = gameObject.AddComponent<AudioSource>();
            for (int i = 0; i < 4; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                _sfxPool.Add(src);
            }
            ApplyVolumes();
        }

        private void Start()
        {
            if (SaveManager.MusicOn) StartMusic();
        }

        public void ApplyVolumes()
        {
            if (_musicSource != null)
            {
                _musicSource.volume = SaveManager.MusicVolume * 0.45f * _duckFactor;
                _musicSourceB.volume = SaveManager.MusicVolume * 0.45f * _duckFactor;
            }
            foreach (var src in _sfxPool)
                if (src != null) src.volume = SaveManager.SfxVolume;
            if (_voiceSource != null) _voiceSource.volume = SaveManager.VoiceVolume;
        }

        // ---------- Music: original 2-3 minute loop ----------

        // Cheerful royal loop in C major: melody over a C - G - Am - F
        // progression, xylophone-like tones (sine + bright harmonic).
        // One pass is ~2.5 minutes; the coroutine loops it forever.
        private static readonly float[] Melody =
        {
            523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 659.25f,
            523.25f, 587.33f, 659.25f, 783.99f, 659.25f, 587.33f,
            523.25f, 659.25f, 783.99f, 880f, 1046.5f, 880f,
            783.99f, 659.25f, 587.33f, 523.25f, 0f, 0f,
            392f, 523.25f, 659.25f, 783.99f, 659.25f, 523.25f,
            440f, 523.25f, 659.25f, 880f, 783.99f, 659.25f,
            587.33f, 659.25f, 783.99f, 1046.5f, 987.77f, 880f,
            783.99f, 659.25f, 523.25f, 0f, 392f, 523.25f
        };

        private static readonly float[] Bass =
        {
            130.81f, 130.81f, 196f, 196f, 220f, 220f, 174.61f, 174.61f
        };

        public void StartMusic()
        {
            if (_musicLoop == null) _musicLoop = StartCoroutine(MusicLoop());
        }

        public void StopMusic()
        {
            if (_musicLoop != null) { StopCoroutine(_musicLoop); _musicLoop = null; }
            if (_musicSource != null) _musicSource.Stop();
            if (_musicSourceB != null) _musicSourceB.Stop();
        }

        // Cross-fade between the gentle map loop and the slightly more
        // driving in-level loop (faster tempo, brighter melody).
        public void CrossfadeToLevel(bool inLevel)
        {
            if (_inLevelMusic == inLevel) return;
            _inLevelMusic = inLevel;
            StartCoroutine(CrossfadeRoutine(inLevel));
        }

        private IEnumerator CrossfadeRoutine(bool inLevel)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1.2f;
                float k = Mathf.Min(1f, t);
                float baseVol = SaveManager.MusicVolume * 0.45f * _duckFactor;
                if (_musicSource != null)
                    _musicSource.volume = baseVol * (inLevel ? 1f - k : k);
                if (_musicSourceB != null)
                    _musicSourceB.volume = baseVol * (inLevel ? k : 1f - k);
                yield return null;
            }
        }

        // Duck music -6 dB under a win fanfare / praise, then restore.
        public void DuckMusic(float seconds)
        {
            if (_duckRoutine != null) StopCoroutine(_duckRoutine);
            _duckRoutine = StartCoroutine(DuckRoutine(seconds));
        }

        private IEnumerator DuckRoutine(float seconds)
        {
            _duckFactor = 0.5f;
            ApplyVolumes();
            yield return new WaitForSeconds(seconds);
            _duckFactor = 1f;
            ApplyVolumes();
            _duckRoutine = null;
        }

        private IEnumerator MusicLoop()
        {
            int i = 0;
            while (true)
            {
                if (SaveManager.MusicOn)
                {
                    float note = Melody[i % Melody.Length];
                    float bass = Bass[(i / 6) % Bass.Length];
                    float beat = _inLevelMusic ? 0.34f : 0.5f;
                    if (note > 0f)
                    {
                        AudioClip clip = MakeTone(note, beat * 0.95f, 0.32f, true);
                        _musicSource.PlayOneShot(clip);
                    }
                    if (i % 2 == 0)
                    {
                        AudioClip bassClip = MakeTone(bass, beat * 1.8f, 0.20f, false);
                        _musicSourceB.PlayOneShot(bassClip);
                    }
                    i++;
                    yield return new WaitForSeconds(beat);
                }
                else
                {
                    yield return new WaitForSeconds(0.5f);
                }
            }
        }

        // ---------- SFX (pooled, no per-match AudioSource allocation) ----------

        public void PlayClick() { PlayTone(660f, 0.07f, 0.5f); }

        public void PlaySwap()
        {
            PlayTone(440f, 0.08f, 0.5f);
            PlayTone(560f, 0.08f, 0.4f);
        }

        public void PlaySwapSwish()
        {
            PlayTone(300f, 0.12f, 0.35f);
            PlayTone(520f, 0.12f, 0.35f);
        }

        // Match pop with the pitch ladder: 1 + 0.08 * cascade, capped at 1.5.
        public void PlayMatch(int combo)
        {
            float pitch = Mathf.Min(1.5f, 1f + 0.08f * combo);
            float baseFreq = 520f + combo * 80f;
            PlayTonePitched(baseFreq, 0.12f, 0.7f, pitch);
            PlayTonePitched(baseFreq * 1.25f, 0.12f, 0.5f, pitch);
        }

        public void PlaySpecial() { PlayTone(880f, 0.15f, 0.7f); PlayTone(1174f, 0.2f, 0.6f); }
        public void PlayShimmer()
        {
            PlayTone(1046f, 0.1f, 0.5f);
            PlayTone(1318f, 0.12f, 0.5f);
            PlayTone(1568f, 0.18f, 0.5f);
        }
        public void PlayZap() { PlayTone(1200f, 0.08f, 0.6f); PlayTone(800f, 0.1f, 0.5f); }
        public void PlayBoom()
        {
            PlayTone(180f, 0.25f, 0.8f);
            PlayTone(90f, 0.3f, 0.8f);
        }
        public void PlayBlockerThud() { PlayTone(140f, 0.15f, 0.7f); }
        public void PlayShuffle() { PlayTone(500f, 0.08f, 0.5f); PlayTone(700f, 0.08f, 0.5f); PlayTone(900f, 0.1f, 0.5f); }

        public void PlayWin()
        {
            DuckMusic(2.5f);
            PlayTone(523f, 0.15f, 0.7f); PlayTone(659f, 0.15f, 0.7f);
            PlayTone(784f, 0.15f, 0.7f); PlayTone(1046f, 0.3f, 0.7f);
            PlayTone(1318f, 0.4f, 0.6f);
        }

        public void PlayWinFanfare()
        {
            PlayWin();
            PlayShimmer();
        }

        public void PlayLose()
        {
            PlayTone(392f, 0.2f, 0.6f);
            PlayTone(330f, 0.3f, 0.6f);
            PlayTone(262f, 0.45f, 0.6f);
        }

        public void PlayLoseSting() { PlayLose(); }

        // ---------- Praise ladder (original Arabic words) ----------

        // Triggered by candies cleared in one move: 12 / 18 / 24 / 30.
        // Returns the word (or ""), always shown as text by the UI.
        public string PraiseForCleared(int clearedInOneMove)
        {
            if (clearedInOneMove >= 30) return PraiseWords[3];
            if (clearedInOneMove >= 24) return PraiseWords[2];
            if (clearedInOneMove >= 18) return PraiseWords[1];
            if (clearedInOneMove >= 12) return PraiseWords[0];
            return "";
        }

        public void PlayPraise(string word)
        {
            if (!SaveManager.VoiceOn || string.IsNullOrEmpty(word)) return;
            // Voice placeholder: a bright little arpeggio per praise step.
            int step = 0;
            for (int i = 0; i < PraiseWords.Length; i++)
                if (PraiseWords[i] == word) step = i;
            float baseFreq = 784f + step * 110f;
            if (_voiceSource != null)
            {
                AudioClip clip = MakeTone(baseFreq, 0.18f, 0.55f, true);
                _voiceSource.PlayOneShot(clip);
                AudioClip clip2 = MakeTone(baseFreq * 1.25f, 0.25f, 0.5f, true);
                _voiceSource.PlayOneShot(clip2);
            }
        }

        // ---------- Tone helpers ----------

        private void PlayTone(float freq, float duration, float amplitude)
        {
            PlayTonePitched(freq, duration, amplitude, 1f);
        }

        private void PlayTonePitched(float freq, float duration, float amplitude, float pitch)
        {
            if (!SaveManager.SfxOn || _sfxPool.Count == 0) return;
            AudioSource src = _sfxPool[_sfxIndex % _sfxPool.Count];
            _sfxIndex++;
            if (src == null) return;
            src.pitch = pitch;
            AudioClip clip = MakeTone(freq, duration, amplitude, false);
            src.PlayOneShot(clip);
        }

        // Sine tone with a soft fade-out so it never clicks.
        // bright = xylophone-like (adds a fast-decaying 3rd harmonic).
        public static AudioClip MakeTone(float freq, float duration, float amplitude)
        {
            return MakeTone(freq, duration, amplitude, false);
        }

        public static AudioClip MakeTone(float freq, float duration, float amplitude, bool bright)
        {
            int rate = 44100;
            int samples = (int)(rate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float env = 1f - (float)i / samples;
                float v = Mathf.Sin(2f * Mathf.PI * freq * t);
                if (bright)
                    v += 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * env;
                data[i] = v * amplitude * env;
            }
            var clip = AudioClip.Create("tone_" + freq, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
