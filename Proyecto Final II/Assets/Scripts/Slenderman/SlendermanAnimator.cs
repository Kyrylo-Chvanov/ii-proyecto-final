using UnityEngine;

// Traduce los estados del Slenderman a los estados disponibles en su Animator.
[RequireComponent(typeof(Animator))]
public sealed class SlendermanAnimator : MonoBehaviour {
  // Estados existentes en el Animator Controller.
  private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
  private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");

  private Animator animator;
  private SlendermanState currentState;
  // Permite aplicar también el primer estado, aunque sea Idle.
  private bool hasReceivedState;

  // Obtiene el Animator requerido en este mismo GameObject.
  private void Awake() {
    animator = GetComponent<Animator>();
  }

  // Cambia la animación si el estado varía; Chasing usa Walk y los no configurados generan un aviso.
  public void SetState(SlendermanState state) {
    if (hasReceivedState && state == currentState) return;

    currentState = state;
    hasReceivedState = true;

    switch (state) {
      case SlendermanState.Idle:
        animator.CrossFade(IdleState, 0.15f, 0);
        break;

      case SlendermanState.Chasing:
        animator.CrossFade(WalkState, 0.15f, 0);
        break;

      // Estos estados existen en la máquina de estados, pero aún no tienen animación asignada.
      case SlendermanState.Stalking:
      case SlendermanState.Attacking:
        Debug.LogWarning($"No animation is configured for Slenderman state {state}.", this);
        break;
    }
  }
}