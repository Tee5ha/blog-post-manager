import type { CSSProperties } from 'react'
import { clsx, type ClassValue } from 'clsx'

export function cn(...values: ClassValue[]): string {
  return clsx(values)
}

export function revealStyle(index: number): CSSProperties {
  return { '--reveal-index': Math.min(index, 8) } as CSSProperties
}
