using UnityEngine;

// Muestra en la consola cuando Whisper reconoce el comando configurado.
public sealed class WhisperStopCommandDemo : MonoBehaviour {
  [SerializeField] private WhisperStopCommandModule whisperModule;

  private void Awake() {
    if (whisperModule == null) {
      whisperModule = GetComponent<WhisperStopCommandModule>();
    }

    if (whisperModule == null) {
      Debug.LogError("WhisperStopCommandDemo requires a WhisperStopCommandModule.", this);
    }
  }

  private void OnEnable() {
    if (whisperModule != null) {
      whisperModule.StopCommandRecognized += OnStopCommandRecognized;
    }
  }

  private void OnDisable() {
    if (whisperModule != null) {
      whisperModule.StopCommandRecognized -= OnStopCommandRecognized;
    }
  }

  private void OnStopCommandRecognized() {
    Debug.Log("Whisper reconoció la palabra «para».", this);
  }
}
