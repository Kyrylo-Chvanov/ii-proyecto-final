using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;
using UnityEngine.InputSystem;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// Graba al mantener Espacio o la pantalla, transcribe localmente y publica el comando reconocido.
public sealed class WhisperStopCommandModule : MonoBehaviour {
  [Header("Comando")]
  [SerializeField] private string stopCommand = "para";

  [Header("Grabación")]
  [SerializeField, Range(1, 10)] private int maxRecordingSeconds = 5;
  [SerializeField, Range(1, 4)] private int inferenceThreads = 2;

  [Header("Eventos de prueba e integración futura")]
  [SerializeField] private UnityEvent<string> transcriptionReceived = new UnityEvent<string>();
  [SerializeField] private UnityEvent stopCommandRecognized = new UnityEvent();
  [SerializeField] private UnityEvent<string> errorOccurred = new UnityEvent<string>();

  private const int RecordingSampleRate = 16000;
  private const int MinimumRecordingFrames = RecordingSampleRate / 10;
  private const long ModelFileSize = 32152673;
  private const string ModelFileName = "ggml-tiny-q5_1.bin";
  private const string ModelRelativePath = "Whisper/" + ModelFileName;

  private AudioClip recordingClip;
  private string recordingDevice;
  private float recordingStartedAt;
  private bool isRecording;
  private bool isTranscribing;
  private bool destroyed;
  private bool releaseContextWhenTranscriptionCompletes;
  private IntPtr whisperContext = IntPtr.Zero;

  public bool IsRecording => isRecording;
  public bool IsTranscribing => isTranscribing;
  public bool IsReady => whisperContext != IntPtr.Zero;
  public event Action StopCommandRecognized;

  private async void Start() {
    if (Application.platform != RuntimePlatform.Android) {
      ReportError("El runtime local de Whisper está preparado para Android. Ejecuta la demo en un dispositivo Android.");
      return;
    }

    if (!WhisperCommandMatcher.IsSingleWord(stopCommand)) {
      ReportError("El comando debe ser una sola palabra, por ejemplo: para.");
      return;
    }

    try {
      string modelPath = await EnsureLocalModelAsync();
      IntPtr loadedContext = await Task.Run(() => WhisperNativeRuntime.Create(modelPath));

      if (loadedContext == IntPtr.Zero) {
        throw new InvalidOperationException("Whisper no pudo cargar el modelo local.");
      }

      if (destroyed) {
        WhisperNativeRuntime.Destroy(loadedContext);
        return;
      }

      whisperContext = loadedContext;
      Debug.Log("El modelo local Whisper Tiny está listo.", this);
    } catch (Exception exception) {
      if (!destroyed) {
        ReportError($"No se pudo preparar Whisper local: {exception.Message}");
      }
    }
  }

  private void Update() {
    Keyboard keyboard = Keyboard.current;
    bool pressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
    bool released = keyboard != null && keyboard.spaceKey.wasReleasedThisFrame;

    Touchscreen touchscreen = Touchscreen.current;
    if (touchscreen != null) {
      pressed |= touchscreen.primaryTouch.press.wasPressedThisFrame;
      released |= touchscreen.primaryTouch.press.wasReleasedThisFrame;
    }

    if (pressed) {
      StartRecording();
    }

    if (released) {
      StopRecording();
    }

    if (isRecording && Time.unscaledTime - recordingStartedAt >= maxRecordingSeconds) {
      StopRecording();
    }
  }

  private void OnDisable() {
    EndRecording();
  }

  private void OnDestroy() {
    destroyed = true;
    EndRecording();

    if (isTranscribing) {
      releaseContextWhenTranscriptionCompletes = true;
    } else {
      ReleaseWhisperContext();
    }
  }

  // Puede llamarse desde otra interfaz; por defecto se activa al pulsar Espacio.
  public void StartRecording() {
    if (!isActiveAndEnabled || isRecording || isTranscribing) return;
    if (!IsReady) {
      ReportError("Whisper todavía está cargando el modelo local. Inténtalo de nuevo en unos segundos.");
      return;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    if (!Permission.HasUserAuthorizedPermission(Permission.Microphone)) {
      Permission.RequestUserPermission(Permission.Microphone);
      ReportError("Autoriza el uso del micrófono y vuelve a iniciar la grabación.");
      return;
    }
#endif

    string[] devices = Microphone.devices;
    if (devices.Length == 0) {
      ReportError("No se encontró un micrófono disponible.");
      return;
    }

    recordingDevice = devices[0];
    recordingClip = Microphone.Start(recordingDevice, false, maxRecordingSeconds, RecordingSampleRate);
    if (recordingClip == null) {
      recordingDevice = null;
      ReportError("Unity no pudo iniciar la grabación del micrófono.");
      return;
    }

    isRecording = true;
    recordingStartedAt = Time.unscaledTime;
  }

  // Cierra la grabación y pasa sus muestras al modelo local.
  public void StopRecording() {
    if (!isRecording) return;

    int recordedFrames = Microphone.GetPosition(recordingDevice);
    Microphone.End(recordingDevice);
    isRecording = false;
    recordingDevice = null;

    AudioClip clip = recordingClip;
    recordingClip = null;
    if (clip == null) {
      ReportError("La grabación terminó sin generar un clip de audio.");
      return;
    }

    recordedFrames = Mathf.Clamp(recordedFrames, 0, clip.samples);
    if (recordedFrames < MinimumRecordingFrames) {
      Destroy(clip);
      ReportError("La grabación es demasiado corta para transcribirla.");
      return;
    }

    float[] samples = new float[recordedFrames * clip.channels];
    if (!clip.GetData(samples, 0)) {
      Destroy(clip);
      ReportError("Unity no pudo leer las muestras de audio grabadas.");
      return;
    }

    float[] monoSamples = WhisperAudioEncoder.ToMonoFloatSamples(
      samples,
      clip.channels,
      clip.frequency,
      recordedFrames,
      RecordingSampleRate
    );
    Destroy(clip);

    isTranscribing = true;
    Transcribe(monoSamples);
  }

  private async void Transcribe(float[] samples) {
    byte[] transcriptionBuffer = new byte[WhisperNativeRuntime.OutputBufferSize];
    IntPtr context = whisperContext;

    try {
      int textLength = await Task.Run(
        () => WhisperNativeRuntime.Transcribe(
          context,
          samples,
          inferenceThreads,
          transcriptionBuffer
        )
      );

      if (destroyed) return;
      if (textLength < 0) {
        ReportError($"Falló la transcripción local de Whisper (código {textLength}).");
        return;
      }

      string transcription = System.Text.Encoding.UTF8.GetString(transcriptionBuffer, 0, textLength);
      if (string.IsNullOrWhiteSpace(transcription)) {
        ReportError("Whisper no detectó voz en la grabación.");
        return;
      }

      transcriptionReceived?.Invoke(transcription);
      if (WhisperCommandMatcher.ContainsWord(transcription, stopCommand)) {
        stopCommandRecognized?.Invoke();
        StopCommandRecognized?.Invoke();
      }
    } catch (Exception exception) {
      if (!destroyed) {
        ReportError($"Falló la transcripción local de Whisper: {exception.Message}");
      }
    } finally {
      isTranscribing = false;
      if (releaseContextWhenTranscriptionCompletes) {
        ReleaseWhisperContext();
      }
    }
  }

  private async Task<string> EnsureLocalModelAsync() {
    string modelDirectory = Path.Combine(Application.persistentDataPath, "Whisper");
    Directory.CreateDirectory(modelDirectory);

    string modelPath = Path.Combine(modelDirectory, ModelFileName);
    if (IsExpectedModel(modelPath)) return modelPath;
    if (File.Exists(modelPath)) File.Delete(modelPath);

    string temporaryPath = modelPath + ".download";
    if (File.Exists(temporaryPath)) File.Delete(temporaryPath);

    bool installed = false;
    try {
      string modelUrl = Application.streamingAssetsPath.TrimEnd('/', '\\') + "/" + ModelRelativePath;
      using (UnityWebRequest request = UnityWebRequest.Get(modelUrl)) {
        request.downloadHandler = new DownloadHandlerFile(temporaryPath);
        UnityWebRequestAsyncOperation operation = request.SendWebRequest();
        while (!operation.isDone) {
          await Task.Yield();
        }

        if (request.result != UnityWebRequest.Result.Success) {
          throw new IOException($"No se pudo copiar el modelo desde StreamingAssets: {request.error}");
        }
      }

      if (!IsExpectedModel(temporaryPath)) {
        throw new IOException("El archivo del modelo local está incompleto o tiene un tamaño inesperado.");
      }

      File.Move(temporaryPath, modelPath);
      installed = true;
      return modelPath;
    } finally {
      if (!installed && File.Exists(temporaryPath)) {
        File.Delete(temporaryPath);
      }
    }
  }

  private static bool IsExpectedModel(string path) {
    return File.Exists(path) && new FileInfo(path).Length == ModelFileSize;
  }

  private void EndRecording() {
    if (isRecording && !string.IsNullOrEmpty(recordingDevice)) {
      Microphone.End(recordingDevice);
    }

    isRecording = false;
    recordingDevice = null;
    if (recordingClip != null) {
      Destroy(recordingClip);
      recordingClip = null;
    }
  }

  private void ReleaseWhisperContext() {
    IntPtr context = whisperContext;
    whisperContext = IntPtr.Zero;
    if (context != IntPtr.Zero) {
      WhisperNativeRuntime.Destroy(context);
    }
  }

  private void ReportError(string message) {
    Debug.LogError(message, this);
    errorOccurred?.Invoke(message);
  }
}
