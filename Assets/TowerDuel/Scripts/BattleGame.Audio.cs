using UnityEngine;

namespace TowerDuel
{
    public sealed partial class BattleGame
    {
        private enum Cue { Select, Deploy, Shot, Hit, Tower, Rally, Victory, Defeat }
        private AudioSource sound;
        private readonly AudioClip[] cues = new AudioClip[8];
        private bool muted;
        private float nextCombatSound;

        // Original synthesized cues: no audio downloads, codecs or third-party libraries.
        private void SetupAudio()
        {
            if (FindFirstObjectByType<AudioListener>() == null) Camera.main.gameObject.AddComponent<AudioListener>();
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false; sound.spatialBlend = 0; sound.volume = .24f;
            float[] frequencies = { 620, 220, 880, 130, 72, 392, 523, 196 };
            for (int cue = 0; cue < cues.Length; cue++)
            {
                float duration = cue >= 5 ? .55f : cue == 1 ? .16f : .09f;
                const int rate = 22050;
                var samples = new float[Mathf.CeilToInt(rate * duration)];
                var noise = new System.Random(70 + cue);
                float phase = 0;
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = i / (float)rate, progress = t / duration;
                    float frequency = frequencies[cue];
                    if (cue >= 5)
                    {
                        int note = Mathf.Min(2, Mathf.FloorToInt(progress * 3));
                        frequency *= cue == 7 ? Mathf.Pow(.80f, note) : note == 1 ? 1.25f : note == 2 ? 1.5f : 1;
                    }
                    else frequency *= 1 - progress * .35f;
                    phase += 2 * Mathf.PI * frequency / rate;
                    float envelope = Mathf.Min(1, t / .008f) * Mathf.Pow(1 - progress, 2);
                    float wave = Mathf.Sin(phase) * .65f + Mathf.Sin(phase * 2) * .12f;
                    if (cue == 3 || cue == 4) wave += ((float)noise.NextDouble() * 2 - 1) * .25f;
                    samples[i] = wave * envelope;
                }
                cues[cue] = AudioClip.Create("TowerDuel " + (Cue)cue, samples.Length, 1, rate, false);
                cues[cue].SetData(samples, 0);
            }
        }
        private void PlayCue(Cue cue)
        {
            if (!muted && sound != null && cues[(int)cue] != null) sound.PlayOneShot(cues[(int)cue]);
        }
        private void PlayCombatCue(Cue cue)
        {
            if (Time.unscaledTime < nextCombatSound) return;
            nextCombatSound = Time.unscaledTime + .09f;
            PlayCue(cue);
        }
        private void StopAudio() { if (sound != null) sound.Stop(); }
        private void DisposeAudio() { foreach (var clip in cues) if (clip != null) Destroy(clip); }
    }
}
