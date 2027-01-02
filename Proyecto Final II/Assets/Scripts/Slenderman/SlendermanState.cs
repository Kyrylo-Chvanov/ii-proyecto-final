// Estados de comportamiento que puede comunicar el controlador.
public enum SlendermanState {
  Idle,      // Está quieto y usa la animación Idle.
  Stalking,  // Acecha; todavía no tiene una animación propia.
  Chasing,   // Persigue al jugador y usa la animación Walk.
  Attacking  // Ataca; todavía no tiene una animación propia.
}