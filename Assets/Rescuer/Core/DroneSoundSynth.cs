using System;

namespace Rescuer.Core
{
    /// <summary>Placeholder drone sounds, synthesised so the prototype needs no audio files. Loops are seamless.</summary>
    public static class DroneSoundSynth
    {
        const float Tau = 2f * MathF.PI;

        /// <summary>Four slightly detuned motors plus air noise. One second.</summary>
        public static float[] MotorLoop(int rate)
        {
            var data = new float[rate];
            var random = new Random(1);
            var noise = new float[rate];
            for (int i = 0; i < rate; i++) noise[i] = (float)random.NextDouble() * 2f - 1f;

            // The second pass starts from the state the first one ended in, which closes the loop.
            float low = 0f;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < rate; i++) data[i] = low += (noise[i] - low) * 0.12f;

            foreach (int pitch in new[] { 148, 151, 155, 157 }) // Whole Hz fit exactly in one second.
                for (int k = 1; k <= 8; k++)
                    for (int i = 0; i < rate; i++)
                        data[i] += 0.25f / k * MathF.Sin(Tau * pitch * k * i / rate);
            return Normalize(data);
        }

        /// <summary>Blades slapping an obstacle: fast irregular ticks that grab and release. Two seconds.</summary>
        public static float[] ScrapeLoop(int rate)
        {
            var data = new float[rate * 2];
            var random = new Random(2);
            for (float t = 0f; t < 2f; t += 0.011f + 0.007f * (float)random.NextDouble())
            {
                float grab = 0.6f + 0.4f * MathF.Sin(Tau * 6f * t);
                Tick(data, (int)(t * rate), rate, random, grab * (0.5f + 0.5f * (float)random.NextDouble()));
            }
            return Normalize(data);
        }

        /// <summary>One hit: a thump, then blades rattling to a halt.</summary>
        public static float[] Crash(int rate)
        {
            var data = new float[rate / 2];
            var random = new Random(3);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                data[i] = noise * MathF.Exp(-t / 0.02f) + 0.9f * MathF.Sin(Tau * 110f * t) * MathF.Exp(-t / 0.05f);
            }
            float gap = 0.012f;
            for (float t = 0.03f; t < 0.4f; t += gap, gap *= 1.25f)
                Tick(data, (int)(t * rate), rate, random, 0.8f * (1f - t / 0.45f));
            for (int i = 1; i <= 200; i++) data[data.Length - i] *= i / 200f;
            return Normalize(data);
        }

        /// <summary>Someone banging on a pipe: three knocks, then a pause to listen. Three seconds.</summary>
        public static float[] KnockLoop(int rate)
        {
            var data = new float[rate * 3];
            var random = new Random(4);
            foreach (float start in new[] { 0.1f, 0.5f, 0.9f })
                for (int i = 0; i < rate / 3; i++)
                {
                    float t = (float)i / rate;
                    float noise = (float)random.NextDouble() * 2f - 1f;
                    data[(int)(start * rate) + i] += noise * MathF.Exp(-t / 0.003f)
                        + 0.8f * MathF.Sin(Tau * 640f * t) * MathF.Exp(-t / 0.05f)
                        + 0.4f * MathF.Sin(Tau * 1730f * t) * MathF.Exp(-t / 0.03f);
                }
            return Normalize(data);
        }

        static void Tick(float[] data, int start, int rate, Random random, float volume)
        {
            float ring = 1800f + 1400f * (float)random.NextDouble();
            for (int i = 0; i < rate / 40; i++)
            {
                float t = (float)i / rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                float sample = noise * MathF.Exp(-t / 0.002f)
                             + 0.5f * MathF.Sin(Tau * ring * t) * MathF.Exp(-t / 0.004f)
                             + 0.7f * MathF.Sin(Tau * 220f * t) * MathF.Exp(-t / 0.006f);
                data[(start + i) % data.Length] += sample * volume;
            }
        }

        static float[] Normalize(float[] data)
        {
            float peak = 0f;
            foreach (float x in data) peak = MathF.Max(peak, MathF.Abs(x));
            for (int i = 0; i < data.Length; i++) data[i] *= 0.9f / peak;
            return data;
        }
    }
}
