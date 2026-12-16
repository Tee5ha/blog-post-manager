export interface Engraving {
  rosettes: { path: string; accent: boolean }[]
  waves: string[]
}

export const coverWidth = 480
export const coverHeight = 300

function hash(text: string): number {
  let value = 0x811c9dc5
  for (let index = 0; index < text.length; index++) {
    value ^= text.charCodeAt(index)
    value = Math.imul(value, 0x01000193)
  }
  return value >>> 0
}

function random(seed: number): () => number {
  let state = seed
  return () => {
    state = (state + 0x6d2b79f5) | 0
    let t = Math.imul(state ^ (state >>> 15), 1 | state)
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

function gcd(a: number, b: number): number {
  return b === 0 ? a : gcd(b, a % b)
}

function between(next: () => number, min: number, max: number): number {
  return Math.round(min + next() * (max - min))
}

function rosette(cx: number, cy: number, outer: number, inner: number, pen: number, scale: number): string {
  const loops = inner / gcd(outer, inner)
  const steps = Math.min(2400, Math.max(360, loops * 90))
  const end = Math.PI * 2 * loops
  const ratio = (outer - inner) / inner
  const parts: string[] = []
  for (let step = 0; step <= steps; step++) {
    const t = (step / steps) * end
    const x = cx + scale * ((outer - inner) * Math.cos(t) + pen * Math.cos(ratio * t))
    const y = cy + scale * ((outer - inner) * Math.sin(t) - pen * Math.sin(ratio * t))
    parts.push(`${step === 0 ? 'M' : 'L'}${x.toFixed(1)} ${y.toFixed(1)}`)
  }
  return parts.join('')
}

function wave(baseline: number, amplitude: number, frequency: number, phase: number): string {
  const parts: string[] = []
  for (let x = 0; x <= coverWidth; x += 6) {
    const envelope = 0.55 + 0.45 * Math.sin((x / coverWidth) * Math.PI)
    const y = baseline + amplitude * envelope * Math.sin((x / coverWidth) * Math.PI * frequency + phase)
    parts.push(`${x === 0 ? 'M' : 'L'}${x} ${y.toFixed(1)}`)
  }
  return parts.join('')
}

const cache = new Map<string, Engraving>()

export function engrave(seedText: string): Engraving {
  const cached = cache.get(seedText)
  if (cached) return cached

  const next = random(hash(seedText))
  const cx = coverWidth * (0.55 + next() * 0.25)
  const cy = coverHeight * (0.4 + next() * 0.2)
  const outer = between(next, 70, 110)
  const rosettes = [0, 1, 2].map((layer) => {
    const inner = between(next, 9, 38)
    const pen = inner * (0.7 + next() * 0.8)
    const scale = 1.05 - layer * 0.28
    return { path: rosette(cx, cy, outer, inner, pen, scale), accent: layer === 1 }
  })

  const frequency = 2 + next() * 3
  const amplitude = 10 + next() * 16
  const phaseStep = 0.12 + next() * 0.25
  const waves = Array.from({ length: 16 }, (_, index) =>
    wave(coverHeight * 0.18 + index * (coverHeight * 0.042), amplitude, frequency, index * phaseStep),
  )

  const engraving = { rosettes, waves }
  cache.set(seedText, engraving)
  return engraving
}

export function coverSeed(post: { id: string; tags: string[] }): string {
  return `${post.id}:${post.tags.join(',')}`
}
