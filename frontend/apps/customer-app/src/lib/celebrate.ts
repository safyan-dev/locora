import confetti from 'canvas-confetti'

/**
 * A short celebratory burst when an order is placed: two waves from the bottom corners so
 * it feels like a moment, not a glitch. Runs entirely client-side and self-cleans.
 */
export function celebrateOrderPlaced() {
  const defaults = {
    spread: 70,
    ticks: 90,
    gravity: 0.9,
    zIndex: 2000,
    disableForReducedMotion: true,
  }

  // Fire-and-forget: a dropped particle frame is not worth surfacing.
  void confetti({
    ...defaults,
    particleCount: 80,
    origin: { x: 0.2, y: 0.75 },
    angle: 60,
  })

  void confetti({
    ...defaults,
    particleCount: 80,
    origin: { x: 0.8, y: 0.75 },
    angle: 120,
  })

  window.setTimeout(() => {
    void confetti({
      ...defaults,
      particleCount: 50,
      spread: 100,
      startVelocity: 30,
      origin: { x: 0.5, y: 0.7 },
    })
  }, 250)
}
