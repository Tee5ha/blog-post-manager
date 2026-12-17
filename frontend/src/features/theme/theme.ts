import { useCallback, useSyncExternalStore } from 'react'

export type Theme = 'light' | 'dark'

const storageKey = 'editique:theme'

function currentTheme(): Theme {
  return document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light'
}

const listeners = new Set<() => void>()

function subscribe(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

const themeColors: Record<Theme, string> = { light: '#eef0e8', dark: '#0e1512' }

export function setTheme(theme: Theme): void {
  document.documentElement.dataset.theme = theme
  for (const meta of document.querySelectorAll<HTMLMetaElement>('meta[name="theme-color"]')) {
    meta.content = themeColors[theme]
  }
  try {
    localStorage.setItem(storageKey, theme)
  } catch {
    // Theme still applies for this visit.
  }
  for (const listener of listeners) listener()
}

export function useTheme(): { theme: Theme; toggle: () => void } {
  const theme = useSyncExternalStore(subscribe, currentTheme, () => 'light' as const)
  const toggle = useCallback(() => setTheme(currentTheme() === 'dark' ? 'light' : 'dark'), [])
  return { theme, toggle }
}
