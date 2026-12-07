// Royal Candy — procedural audio.
// No audio files are shipped: every sound is a generated tone, and the
// background music is a gentle royal arpeggio scheduled on a loop.
using System.Collections;
using UnityEngine;

namespace RoyalCandy
{
    public class AudioManager : MonoBehaviour
    {
        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private Coroutine _musicLoop;

        private void Awake()
        {
            // Make sure an AudioListener exists so the tones can be heard.
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
                if (cam != null) cam.gameObject.AddComponent<AudioListener>();
                else new GameObject("AudioListener").AddComponent<AudioListener>();
            }
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = false;
            ApplyVolumes();
        }

        private void Start()
        {
            if (SaveManager.MusicOn) StartMusic();
        }

        public void ApplyVolumes()
        {
            if (_sfxSource != null) _sfxSource.volume = SaveManager.SfxVolume;
            if (_musicSource != null) _musicSource.volume = SaveManager.MusicVolume * 0.5f;
        }

        public void StartMusic()
        {
            if (_musicLoop == null) _musicLoop = StartCoroutine(MusicLoop());
        }

        public void StopMusic()
        {
            if (_musicLoop != null) { StopCoroutine(_musicLoop); _musicLoop = null; }
            _musicSource.Stop();
        }

        public void PlayClick() { PlayTone(660f, 0.07f, 0.5f); }
        public void PlaySwap() { PlayTone(440f, 0.08f, 0.5f); PlayTone(560f, 0.08f, 0.4f); }

        public void PlayMatch(int combo)
        {
            float baseFreq = 520f + combo * 80f;
            PlayTone(baseFreq, 0.12f, 0.7f);
            PlayTone(baseFreq * 1.25f, 0.12f, 0.5f);
        }

        public void PlaySpecial() { PlayTone(880f, 0.15f, 0.7f); PlayTone(1174f, 0.2f, 0.6f); }
        public void PlayWin()
        {
            PlayTone(523f, 0.15f, 0.7f); PlayTone(659f, 0.15f, 0.7f);
            PlayTone(784f, 0.15f, 0.7f); PlayTone(1046f, 0.3f, 0.7f);
        }
        public void PlayLose() { PlayTone(392f, 0.2f, 0.6f); PlayTone(330f, 0.3f, 0.6f); }

        private void PlayTone(float freq, float duration, float amplitude)
        {
            if (!SaveManager.SfxOn || _sfxSource == null) return;
            AudioClip clip = MakeTone(freq, duration, amplitude);
            _sfxSource.PlayOneShot(clip);
        }

        // Sine tone with a soft fade-out so it never clicks.
        public static AudioClip MakeTone(float freq, float duration, float amplitude)
        {
            int rate = 44100;
            int samples = (int)(rate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float env = 1f - (float)i / samples;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * amplitude * env;
            }
            var clip = AudioClip.Create("tone_" + freq, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private IEnumerator MusicLoop()
        {
            // Royal arpeggio: C - E - G - C' - G - E, gentle and looping.
            float[] notes = { 261.6f, 329.6f, 392f, 523.2f, 392f, 329.6f };
            int i = 0;
            while (true)
            {
                if (SaveManager.MusicOn)
                {
                    AudioClip clip = MakeTone(notes[i % notes.Length], 0.5f, 0.35f);
                    _musicSource.PlayOneShot(clip);
                }
                i++;
                yield return new WaitForSeconds(0.55f);
            }
        }
    }
}
