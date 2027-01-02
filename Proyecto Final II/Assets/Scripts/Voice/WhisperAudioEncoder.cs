using System;
using System.IO;
using System.Text;

// Convierte muestras flotantes intercaladas a WAV PCM16 mono.
public static class WhisperAudioEncoder {
  public static float[] ToMonoFloatSamples(
    float[] interleavedSamples,
    int channels,
    int sampleRate,
    int frameCount,
    int targetSampleRate
  ) {
    if (interleavedSamples == null) {
      throw new ArgumentNullException(nameof(interleavedSamples));
    }
    if (channels <= 0) throw new ArgumentOutOfRangeException(nameof(channels));
    if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
    if (targetSampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(targetSampleRate));
    if (frameCount <= 0 || frameCount > interleavedSamples.Length / channels) {
      throw new ArgumentOutOfRangeException(nameof(frameCount));
    }

    float[] monoSamples = new float[frameCount];
    for (int frame = 0; frame < frameCount; frame++) {
      float sample = 0f;
      int firstChannel = frame * channels;
      for (int channel = 0; channel < channels; channel++) {
        sample += interleavedSamples[firstChannel + channel];
      }
      monoSamples[frame] = sample / channels;
    }

    if (sampleRate == targetSampleRate) return monoSamples;

    int targetFrameCount = checked((int)Math.Round(frameCount * (double)targetSampleRate / sampleRate));
    float[] resampled = new float[targetFrameCount];
    for (int frame = 0; frame < targetFrameCount; frame++) {
      double sourcePosition = frame * (double)sampleRate / targetSampleRate;
      int left = Math.Min((int)sourcePosition, frameCount - 1);
      int right = Math.Min(left + 1, frameCount - 1);
      float blend = (float)(sourcePosition - left);
      resampled[frame] = monoSamples[left] + (monoSamples[right] - monoSamples[left]) * blend;
    }

    return resampled;
  }

  public static byte[] ToMonoPcm16Wav(
    float[] interleavedSamples,
    int channels,
    int sampleRate,
    int frameCount
  ) {
    if (interleavedSamples == null) {
      throw new ArgumentNullException(nameof(interleavedSamples));
    }
    if (channels <= 0) throw new ArgumentOutOfRangeException(nameof(channels));
    if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
    if (frameCount <= 0 || frameCount > interleavedSamples.Length / channels) {
      throw new ArgumentOutOfRangeException(nameof(frameCount));
    }

    int dataSize = checked(frameCount * sizeof(short));
    using (MemoryStream stream = new MemoryStream(44 + dataSize))
    using (BinaryWriter writer = new BinaryWriter(stream)) {
      writer.Write(Encoding.ASCII.GetBytes("RIFF"));
      writer.Write(36 + dataSize);
      writer.Write(Encoding.ASCII.GetBytes("WAVE"));
      writer.Write(Encoding.ASCII.GetBytes("fmt "));
      writer.Write(16);
      writer.Write((short)1);
      writer.Write((short)1);
      writer.Write(sampleRate);
      writer.Write(sampleRate * sizeof(short));
      writer.Write((short)sizeof(short));
      writer.Write((short)16);
      writer.Write(Encoding.ASCII.GetBytes("data"));
      writer.Write(dataSize);

      for (int frame = 0; frame < frameCount; frame++) {
        float monoSample = 0f;
        int firstChannel = frame * channels;
        for (int channel = 0; channel < channels; channel++) {
          monoSample += interleavedSamples[firstChannel + channel];
        }

        monoSample /= channels;
        monoSample = Math.Max(-1f, Math.Min(1f, monoSample));
        short pcmSample = (short)(monoSample < 0f ? monoSample * 32768f : monoSample * 32767f);
        writer.Write(pcmSample);
      }

      writer.Flush();
      return stream.ToArray();
    }
  }
}
