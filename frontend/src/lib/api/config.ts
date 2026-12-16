const configured: unknown = import.meta.env.VITE_API_URL

export const apiBaseUrl = (
  typeof configured === 'string' && configured.length > 0 ? configured : '/api'
).replace(/\/$/, '')
