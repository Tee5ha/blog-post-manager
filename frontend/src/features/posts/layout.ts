export const featuredCount = 2

export function splitFrontPage<T>(stories: T[]): { featured: T[]; columns: T[] } {
  return { featured: stories.slice(0, featuredCount), columns: stories.slice(featuredCount) }
}
