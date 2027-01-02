using UnityEngine;

// Ajusta la intensidad del sonido según la distancia entre el Slenderman y el jugador.
[RequireComponent(typeof(AudioSource))]
public sealed class SlendermanAudio : MonoBehaviour {
  // Distancia desde la que el sonido comienza a escucharse.
  [SerializeField, Min(0.01f)] private float activationDistance = 30f;
  
  // Volumen máximo cuando el jugador está junto al Slenderman.
  [SerializeField, Range(0f, 1f)] private float maxVolume = 0.1f;
  
  // Rapidez con la que el volumen alcanza el nivel calculado.
  [SerializeField, Min(0f)] private float volumeFadeSpeed = 1.0f;

  private AudioSource audioSource;

  // Prepara el AudioSource como música ambiental; el volumen se controla por distancia.
  private void Awake() {
    audioSource = GetComponent<AudioSource>();
    if (audioSource == null) {
      Debug.LogError("SlendermanAudio requires an AudioSource on the same GameObject.", this);
      return;
    }
    
    if (audioSource.clip == null) {
      Debug.LogError("SlendermanAudio requires an audio clip on its AudioSource.", this);
      return;
    }

    // Evita que la atenuación espacial del AudioSource se sume a la atenuación por distancia.
    audioSource.volume = 0f;
    audioSource.spatialBlend = 0f;
  }

  // Suaviza el volumen según la distancia.
  public void UpdateDistance(float distance) {
    if (audioSource == null || audioSource.clip == null) return;

    float proximity = 1f - Mathf.Clamp01(distance / Mathf.Max(0.01f, activationDistance));
    float targetVolume = proximity * maxVolume;
    audioSource.volume = Mathf.MoveTowards(
      audioSource.volume,
      targetVolume,
      volumeFadeSpeed * Time.deltaTime
    );
  }

  // Devuelve el audio al silencio cuando se desactiva el controlador.
  public void ResetIntensity() {
    if (audioSource != null) {
      audioSource.volume = 0f;
    }
  }
}
