using System;

namespace Pivot.Game
{
    /// <summary>All sound is computed, so there are no audio files to license or ship. Plain math, safe on any thread.</summary>
    public static class SoundSynth
    {
        public const int Rate = 44100, MusicRate = 22050;

        /// <summary>A soft wooden tap with a little pitch in it.</summary>
        public static float[] Tap(float pitch, float length, float body)
        {
            var s = new float[(int)(Rate * length)];
            uint noise = 7;
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate;
                noise = noise * 1664525 + 1013904223;
                double click = (noise / (double)uint.MaxValue * 2 - 1) * Math.Exp(-t * 900) * 0.25;
                double tone = Math.Sin(2 * Math.PI * pitch * t) * Math.Exp(-t * 34) + Math.Sin(2 * Math.PI * pitch * 2.76 * t) * Math.Exp(-t * 80) * 0.3;
                s[i] = (float)((tone * body + click) * Math.Min(1, t * 1500) * Fade(i, s.Length));
            }
            return s;
        }

        /// <summary>A rounded bell made of a few notes, each starting a little later.</summary>
        public static float[] Bells(float[] notes, float step, float length, float gain)
        {
            var s = new float[(int)(Rate * (length + step * notes.Length))];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(n * step * Rate);
                for (int i = start; i < s.Length; i++)
                {
                    double t = (i - start) / (double)Rate, w = 2 * Math.PI * notes[n] * t;
                    s[i] += (float)((Math.Sin(w) + 0.22 * Math.Sin(2 * w) * Math.Exp(-t * 6) + 0.08 * Math.Sin(3.01 * w) * Math.Exp(-t * 12))
                        * Math.Exp(-t * 4.2 / length) * Math.Min(1, t * 160) * gain);
                }
            }
            for (int i = 0; i < s.Length; i++) s[i] *= Fade(i, s.Length);
            return s;
        }

        /// <summary>Thirty-two seconds of slow chords. Every note wraps around the end, so the loop has no seam.</summary>
        public static float[] Music()
        {
            const double chordLength = 8;
            double[][] chords =
            {
                new[] { 146.83, 220.0, 277.18, 329.63 }, new[] { 123.47, 185.0, 220.0, 293.66 },
                new[] { 98.0, 196.0, 246.94, 293.66 }, new[] { 110.0, 164.81, 246.94, 277.18 }
            };
            int total = (int)(MusicRate * chordLength * chords.Length);
            var s = new float[total];
            for (int c = 0; c < chords.Length; c++)
                for (int n = 0; n < chords[c].Length; n++)
                {
                    int start = (int)((c * chordLength + n * 0.9) * MusicRate), length = (int)(chordLength * 1.5 * MusicRate);
                    double step = 2 * Math.PI * chords[c][n] / MusicRate;
                    for (int i = 0; i < length; i++)
                    {
                        double p = i / (double)length, envelope = Math.Sin(Math.PI * p); envelope *= envelope;
                        s[(start + i) % total] += (float)((Math.Sin(step * i) + 0.35 * Math.Sin(step * 1.003 * i)) * envelope * 0.11);
                    }
                }
            return s;
        }

        static float Fade(int i, int length) => Math.Min(1f, (length - i) / 400f);
    }
}
