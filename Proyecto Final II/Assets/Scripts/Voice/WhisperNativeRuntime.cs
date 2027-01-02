using System;
using System.Runtime.InteropServices;

// Conecta el módulo de Unity con la biblioteca Whisper compilada para Android.
internal static class WhisperNativeRuntime {
  private const string LibraryName = "whisper_unity";
  public const int OutputBufferSize = 4096;

  [DllImport(LibraryName, EntryPoint = "whisper_unity_create", CallingConvention = CallingConvention.Cdecl)]
  private static extern IntPtr CreateNative([MarshalAs(UnmanagedType.LPUTF8Str)] string modelPath);

  [DllImport(LibraryName, EntryPoint = "whisper_unity_transcribe", CallingConvention = CallingConvention.Cdecl)]
  private static extern int TranscribeNative(
    IntPtr context,
    [In] float[] samples,
    int sampleCount,
    int threadCount,
    [Out] byte[] output,
    int outputCapacity
  );

  [DllImport(LibraryName, EntryPoint = "whisper_unity_destroy", CallingConvention = CallingConvention.Cdecl)]
  private static extern void DestroyNative(IntPtr context);

  public static IntPtr Create(string modelPath) {
    return CreateNative(modelPath);
  }

  public static int Transcribe(IntPtr context, float[] samples, int threadCount, byte[] output) {
    if (output == null) throw new ArgumentNullException(nameof(output));
    return TranscribeNative(
      context,
      samples,
      samples.Length,
      Math.Max(1, threadCount),
      output,
      output.Length
    );
  }

  public static void Destroy(IntPtr context) {
    DestroyNative(context);
  }
}
