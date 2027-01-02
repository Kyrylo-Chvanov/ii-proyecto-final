using UnityEngine;

// Reproduce el sonido ambiental en bucle y como audio 2D.
public sealed class EnviromentalAudio : MonoBehaviour {
  [SerializeField] private AudioClip ambientClip;
  [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.12f;

  private AudioSource audioSource;

  private void Awake() {
    audioSource = GetComponent<AudioSource>();
    if (audioSource == null) {
      audioSource = gameObject.AddComponent<AudioSource>();
    }

    if (ambientClip == null) {
      Debug.LogError("EnviromentalAudio requires an ambient audio clip.", this);
      enabled = false;
      return;
    }

    audioSource.clip = ambientClip;
    audioSource.volume = ambientVolume;
    audioSource.loop = true;
    audioSource.playOnAwake = false;
    audioSource.spatialBlend = 0f;
  }

  private void OnEnable() {
    if (audioSource != null && audioSource.clip != null) {
      audioSource.Play();
    }
  }

  private void OnDisable() {
    if (audioSource != null) {
      audioSource.Stop();
    }
  }
}
