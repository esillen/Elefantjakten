using System;
using System.IO;
using UnityEditor;

public static class GenerateAudioAssets
{
    private const int SampleRate = 44100;
    private const string AudioRoot = "Assets/ElephantHunt/Audio";
    private static uint noiseState = 0xC0FFEEu;

    public static string All()
    {
        Directory.CreateDirectory(AudioRoot);
        WriteMono(AudioRoot + "/DeerDeath.wav", AnimalVoice(0, 0.72f));
        WriteMono(AudioRoot + "/BoarDeath.wav", AnimalVoice(1, 0.82f));
        WriteMono(AudioRoot + "/JaguarDeath.wav", AnimalVoice(2, 1.05f));
        WriteMono(AudioRoot + "/TapirDeath.wav", AnimalVoice(3, 0.68f));
        WriteMono(AudioRoot + "/CapybaraDeath.wav", AnimalVoice(4, 0.62f));
        WriteMono(AudioRoot + "/ArrowRelease.wav", ArrowRelease());
        WriteStereo(AudioRoot + "/DreamyJungleLoop.wav", DreamyJungleLoop());
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return "Generated 5 animal voices, 1 arrow release, and 1 jungle music loop.";
    }

    private static float[] AnimalVoice(int species, float duration)
    {
        int count = (int)(duration * SampleRate);
        var samples = new float[count];
        double phase = 0.0;
        float smoothNoise = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float p = i / (float)(count - 1);
            float envelope = Math.Min(1f, t / 0.018f) * Pow(1f - p, species == 2 ? 1.05f : 1.7f);
            smoothNoise += (Noise() - smoothNoise) * (species == 2 ? 0.16f : 0.08f);
            float frequency;
            float sample;
            switch (species)
            {
                case 0: // Deer: bright descending yelp.
                    frequency = Lerp(920f, 330f, p) * (1f + 0.025f * Sin(t * 34f));
                    phase += TwoPi * frequency / SampleRate;
                    sample = Sin(phase) * 0.66f + Sin(phase * 2.03) * 0.18f + smoothNoise * 0.1f;
                    break;
                case 1: // Boar: low chesty grunt.
                    frequency = Lerp(145f, 72f, p);
                    phase += TwoPi * frequency / SampleRate;
                    sample = Sin(phase) * 0.55f + Sin(phase * 0.5) * 0.25f + smoothNoise * 0.28f;
                    break;
                case 2: // Jaguar: rough, trembling growl.
                    frequency = Lerp(210f, 92f, p) * (1f + 0.06f * Sin(t * 22f));
                    phase += TwoPi * frequency / SampleRate;
                    sample = (Sin(phase) * 0.4f + Sin(phase * 1.51) * 0.24f + smoothNoise * 0.48f) * (0.76f + 0.24f * Sin(t * 31f));
                    break;
                case 3: // Tapir: nasal chirp-squeal.
                    frequency = Lerp(640f, 230f, p) * (1f + 0.07f * Sin(t * 48f));
                    phase += TwoPi * frequency / SampleRate;
                    sample = Sin(phase) * 0.58f + Sin(phase * 2f) * 0.16f + smoothNoise * 0.12f;
                    break;
                default: // Capybara: two soft whistles.
                    float pulse = p < 0.48f ? 1f - p / 0.48f : Pow(1f - (p - 0.48f) / 0.52f, 1.2f);
                    frequency = p < 0.48f ? Lerp(1050f, 760f, p / 0.48f) : Lerp(850f, 570f, (p - 0.48f) / 0.52f);
                    phase += TwoPi * frequency / SampleRate;
                    sample = (Sin(phase) * 0.68f + Sin(phase * 2f) * 0.08f) * pulse;
                    break;
            }
            samples[i] = SoftClip(sample * envelope * 0.9f);
        }
        return samples;
    }

    private static float[] ArrowRelease()
    {
        const float duration = 0.58f;
        int count = (int)(duration * SampleRate);
        var samples = new float[count];
        double stringPhase = 0.0;
        float smoothNoise = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float p = i / (float)(count - 1);
            float stringEnvelope = (float)Math.Exp(-t * 15f);
            float whooshEnvelope = Pow((float)Math.Sin(Math.PI * Math.Min(1f, p * 1.45f)), 1.7f) * Pow(1f - p, 0.8f);
            float frequency = Lerp(310f, 145f, p);
            stringPhase += TwoPi * frequency / SampleRate;
            smoothNoise += (Noise() - smoothNoise) * 0.2f;
            float stringSound = (Sin(stringPhase) + 0.4f * Sin(stringPhase * 2.02)) * stringEnvelope;
            float sample = stringSound * 0.48f + smoothNoise * whooshEnvelope * 0.62f;
            samples[i] = SoftClip(sample);
        }
        return samples;
    }

    private static (float[] left, float[] right) DreamyJungleLoop()
    {
        const float duration = 16f;
        int count = (int)(duration * SampleRate);
        var left = new float[count];
        var right = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float wobble = 0.72f + 0.28f * Sin(t * 0.23f);
            float drone = Sin(TwoPi * 73.4375f * t) * 0.07f + Sin(TwoPi * 110f * t + Sin(t * 0.31f)) * 0.035f;
            left[i] = drone * wobble;
            right[i] = drone * (1.45f - wobble);
        }

        float[] scale = { 293.66f, 349.23f, 392f, 440f, 523.25f, 440f, 392f, 349.23f };
        int[] melody = { 0, 2, 4, 3, 1, 5, 2, 6, 4, 1, 3, 7, 2, 5, 1, 4 };
        for (int step = 0; step < 32; step++)
            AddMarimba(left, right, step * 0.5f, scale[melody[step % melody.Length]], step % 4 < 2 ? -0.32f : 0.32f);

        for (int beat = 0; beat < 8; beat++)
            AddDrum(left, right, beat * 2f, beat % 2 == 0 ? -0.08f : 0.08f);

        for (int step = 0; step < 64; step++)
            AddShaker(left, right, step * 0.25f, step % 2 == 0 ? -0.55f : 0.55f);

        AddBird(left, right, 3.15f, 1180f, -0.65f);
        AddBird(left, right, 7.7f, 1460f, 0.62f);
        AddBird(left, right, 12.35f, 980f, -0.25f);

        for (int i = 0; i < count; i++)
        {
            left[i] = SoftClip(left[i] * 0.82f);
            right[i] = SoftClip(right[i] * 0.82f);
        }
        return (left, right);
    }

    private static void AddMarimba(float[] left, float[] right, float start, float frequency, float pan)
    {
        AddTone(left, right, start, 0.46f, frequency, pan, 0.23f, 8.5f, true);
    }

    private static void AddDrum(float[] left, float[] right, float start, float pan)
    {
        int first = (int)(start * SampleRate);
        int length = (int)(0.38f * SampleRate);
        double phase = 0.0;
        for (int i = 0; i < length && first + i < left.Length; i++)
        {
            float p = i / (float)length;
            float frequency = Lerp(105f, 48f, p);
            phase += TwoPi * frequency / SampleRate;
            float sample = Sin(phase) * Pow(1f - p, 3.5f) * 0.38f;
            Pan(left, right, first + i, sample, pan);
        }
    }

    private static void AddShaker(float[] left, float[] right, float start, float pan)
    {
        int first = (int)(start * SampleRate);
        int length = (int)(0.055f * SampleRate);
        float previous = 0f;
        for (int i = 0; i < length && first + i < left.Length; i++)
        {
            float p = i / (float)length;
            float current = Noise();
            float high = current - previous;
            previous = current;
            Pan(left, right, first + i, high * Pow(1f - p, 2.2f) * 0.055f, pan);
        }
    }

    private static void AddBird(float[] left, float[] right, float start, float frequency, float pan)
    {
        int first = (int)(start * SampleRate);
        int length = (int)(0.42f * SampleRate);
        double phase = 0.0;
        for (int i = 0; i < length && first + i < left.Length; i++)
        {
            float p = i / (float)length;
            float f = frequency * (1f + p * 0.72f + 0.05f * Sin(p * 34f));
            phase += TwoPi * f / SampleRate;
            float sample = Sin(phase) * (float)Math.Sin(Math.PI * p) * 0.075f;
            Pan(left, right, first + i, sample, pan);
        }
    }

    private static void AddTone(float[] left, float[] right, float start, float duration, float frequency, float pan, float volume, float decay, bool woody)
    {
        int first = (int)(start * SampleRate);
        int length = (int)(duration * SampleRate);
        for (int i = 0; i < length && first + i < left.Length; i++)
        {
            float t = i / (float)SampleRate;
            float attack = Math.Min(1f, t / 0.008f);
            float envelope = attack * (float)Math.Exp(-t * decay);
            float phase = TwoPi * frequency * t;
            float sample = Sin(phase) + (woody ? 0.42f * Sin(phase * 2.01f) + 0.16f * Sin(phase * 3.98f) : 0f);
            Pan(left, right, first + i, sample * envelope * volume, pan);
        }
    }

    private static void Pan(float[] left, float[] right, int index, float sample, float pan)
    {
        left[index] += sample * (0.5f - pan * 0.5f);
        right[index] += sample * (0.5f + pan * 0.5f);
    }

    private static void WriteMono(string path, float[] samples)
    {
        using (var stream = File.Create(Path.GetFullPath(path)))
        using (var writer = new BinaryWriter(stream))
        {
            WriteHeader(writer, 1, samples.Length);
            foreach (float sample in samples)
                writer.Write((short)(Clamp(sample, -1f, 1f) * short.MaxValue));
        }
    }

    private static void WriteStereo(string path, (float[] left, float[] right) samples)
    {
        using (var stream = File.Create(Path.GetFullPath(path)))
        using (var writer = new BinaryWriter(stream))
        {
            WriteHeader(writer, 2, samples.left.Length);
            for (int i = 0; i < samples.left.Length; i++)
            {
                writer.Write((short)(Clamp(samples.left[i], -1f, 1f) * short.MaxValue));
                writer.Write((short)(Clamp(samples.right[i], -1f, 1f) * short.MaxValue));
            }
        }
    }

    private static void WriteHeader(BinaryWriter writer, short channels, int sampleCount)
    {
        int dataBytes = sampleCount * channels * 2;
        writer.Write(new[] { 'R', 'I', 'F', 'F' });
        writer.Write(36 + dataBytes);
        writer.Write(new[] { 'W', 'A', 'V', 'E' });
        writer.Write(new[] { 'f', 'm', 't', ' ' });
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(channels);
        writer.Write(SampleRate);
        writer.Write(SampleRate * channels * 2);
        writer.Write((short)(channels * 2));
        writer.Write((short)16);
        writer.Write(new[] { 'd', 'a', 't', 'a' });
        writer.Write(dataBytes);
    }

    private static float Noise()
    {
        noiseState ^= noiseState << 13;
        noiseState ^= noiseState >> 17;
        noiseState ^= noiseState << 5;
        return (noiseState / (float)uint.MaxValue) * 2f - 1f;
    }

    private const float TwoPi = (float)(Math.PI * 2.0);
    private static float Sin(double value) => (float)Math.Sin(value);
    private static float Pow(float value, float power) => (float)Math.Pow(Math.Max(0f, value), power);
    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
    private static float SoftClip(float value) => (float)Math.Tanh(value * 1.15f);
}
