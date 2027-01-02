using System;
using UnityEngine;

// Proporciona la posición y la distancia al jugador objetivo.
public sealed class PlayerTracker {
  private readonly Transform target;

  // Guarda el Transform del jugador que el controlador ya encontró.
  public PlayerTracker(Transform target) {
    if (target == null) {
      throw new ArgumentNullException(nameof(target));
    }

    this.target = target;
  }

  // Devuelve la posición actual del jugador en el mundo.
  public Vector3 GetTarget() {
    return target.position;
  }

  // Calcula la distancia entre el jugador y la posición indicada.
  public float GetDistance(Vector3 position) {
    return Vector3.Distance(target.position, position);
  }
}