using UnityEngine;
using UnityEngine.AI;

// Controla la persecución y coordina el seguimiento, el audio y las animaciones del Slenderman.
public sealed class SlendermanController : MonoBehaviour {
  // Intervalo entre actualizaciones.
  [SerializeField] private float destinationRefreshInterval = 0.2f;
  
  // Distancia mínima entre el agente y el jugador.
  [SerializeField] private float stoppingDistance = 3.0f;
  
  // Momento en que debe calcularse de nuevo la ruta.
  private float nextDestinationUpdate;
  
  // Evita repetir el mismo aviso mientras siga sin poder calcular una ruta.
  private bool destinationWarningLogged;
  
  // Estado que se comunica al animador en cada actualización.
  private SlendermanState currentState = SlendermanState.Idle;
  
  // Componentes auxiliares del Slenderman.
  private NavMeshAgent agent;
  private SlendermanAnimator slendermanAnimator;
  private SlendermanAudio slendermanAudio;
  private PlayerTracker playerTracker;

  private void Awake() {
    agent = GetComponent<NavMeshAgent>();
    slendermanAnimator = GetComponent<SlendermanAnimator>();
    slendermanAudio = GetComponent<SlendermanAudio>();

    Rigidbody body = GetComponent<Rigidbody>();
    if (body != null) {
      body.isKinematic = true;
    }
  }

  private void Start() {
    if (agent == null) {
      Debug.LogError("SlendermanController requires a NavMeshAgent on the same GameObject.", this);
      enabled = false;
      return;
    }

    if (slendermanAnimator == null) {
      Debug.LogError("SlendermanController requires a SlendermanAnimator on the same GameObject.", this);
      enabled = false;
      return;
    }

    if (slendermanAudio == null) {
      Debug.LogError("SlendermanController requires a SlendermanAudio on the same GameObject.", this);
      enabled = false;
      return;
    }

    GameObject player = GameObject.FindGameObjectWithTag("Player");
    if (player == null) {
      Debug.LogError("SlendermanController could not find a GameObject tagged Player.", this);
      enabled = false;
      return;
    }

    playerTracker = new PlayerTracker(player.transform);
    if (!agent.isOnNavMesh) {
      Debug.LogError("Slenderman's NavMeshAgent is not on a NavMesh.", this);
      enabled = false;
      return;
    }

    agent.stoppingDistance = stoppingDistance;
    agent.isStopped = false;
    UpdateDestination();
  }

  private void Update() {
    if (!agent.isOnNavMesh) {
      Debug.LogError("Slenderman's NavMeshAgent left the NavMesh.", this);
      enabled = false;
      return;
    }

    if (Time.time >= nextDestinationUpdate) {
      UpdateDestination();
    }

    currentState = agent.velocity.sqrMagnitude > 0.01f
      ? SlendermanState.Chasing
      : SlendermanState.Idle;
    slendermanAnimator.SetState(currentState);
    slendermanAudio.UpdateDistance(playerTracker.GetDistance(transform.position));
  }

  // Silencia el efecto si este controlador se desactiva.
  private void OnDisable() {
    if (slendermanAudio != null) {
      slendermanAudio.ResetIntensity();
    }
  }

  // Actualiza el destino del agente y limita los avisos de ruta fallida a uno por fallo.
  private void UpdateDestination() {
    if (!agent.SetDestination(playerTracker.GetTarget()) && !destinationWarningLogged) {
      Debug.LogWarning("Slenderman could not calculate a path to the Player.", this);
      destinationWarningLogged = true;
    } else {
      destinationWarningLogged = false;
    }

    nextDestinationUpdate = Time.time + destinationRefreshInterval;
  }
}
