using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Follows the Player using a NavMeshAgent and switches between idle and walk animations.
/// </summary>
public sealed class SlendermanChase : MonoBehaviour {
  private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
  private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");

  [SerializeField] private float destinationRefreshInterval = 0.2f;
  [SerializeField] private float stoppingDistance = 1.5f;

  private NavMeshAgent agent;
  private Animator animator;
  private Transform target;
  private float nextDestinationUpdate;
  private bool isWalking;
  private bool destinationWarningLogged;

  private void Awake() {
    agent = GetComponent<NavMeshAgent>();
    animator = GetComponent<Animator>();

    // Let the NavMeshAgent move the character instead of physics.
    Rigidbody body = GetComponent<Rigidbody>();
    if (body != null) {
      body.isKinematic = true;
    }
  }

  private void Start() {
    if (agent == null) {
      Debug.LogError("SlendermanChase requires a NavMeshAgent on the same GameObject.", this);
      enabled = false;
      return;
    }

    if (animator == null) {
      Debug.LogError("SlendermanChase requires an Animator on the same GameObject.", this);
      enabled = false;
      return;
    }

    GameObject player = GameObject.FindGameObjectWithTag("Player");
    if (player == null) {
      Debug.LogError("SlendermanChase could not find a GameObject tagged Player.", this);
      enabled = false;
      return;
    }

    target = player.transform;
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

    // Periodically refresh the path to follow the Player's latest position.
    if (Time.time >= nextDestinationUpdate) {
      UpdateDestination();
    }

    bool moving = agent.velocity.sqrMagnitude > 0.01f;
    if (moving != isWalking) {
      // Change state only when movement changes, so the animation is not restarted each frame.
      animator.CrossFade(moving ? WalkState : IdleState, 0.15f, 0);
      isWalking = moving;
    }
  }

  /*
  private bool isChasing;

  private void OnEnable() {
    CardboardPlayer.InteractiveCollected += OnInteractiveCollected;
  }

  private void OnDisable() {
    CardboardPlayer.InteractiveCollected -= OnInteractiveCollected;
  }

  private void OnInteractiveCollected(GameObject collectedObject) {
    if (isChasing || collectedObject == null) return;

    isChasing = true;
    agent.isStopped = false;
    UpdateDestination();
  }
  */

  private void UpdateDestination() {
    if (!agent.SetDestination(target.position) && !destinationWarningLogged) {
      Debug.LogWarning("Slenderman could not calculate a path to the Player.", this);
      destinationWarningLogged = true;
    } else {
      destinationWarningLogged = false;
    }

    nextDestinationUpdate = Time.time + destinationRefreshInterval;
  }
}
