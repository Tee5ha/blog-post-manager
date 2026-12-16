import GithubSlugger from 'github-slugger'

export interface Heading {
  id: string
  text: string
  level: 2 | 3
}

function plain(text: string): string {
  return text
    .replace(/!\[([^\]]*)\]\([^)]*\)/g, '$1')
    .replace(/\[([^\]]*)\]\([^)]*\)/g, '$1')
    .replace(/[*_`~]/g, '')
    .trim()
}

export function extractHeadings(markdown: string): Heading[] {
  const slugger = new GithubSlugger()
  const headings: Heading[] = []
  let inFence = false
  for (const line of markdown.split('\n')) {
    if (/^\s*(```|~~~)/.test(line)) inFence = !inFence
    if (inFence) continue
    const match = /^(#{1,6})\s+(.+?)\s*#*\s*$/.exec(line)
    if (!match?.[1] || !match[2]) continue
    const text = plain(match[2])
    const id = slugger.slug(text)
    const level = match[1].length
    if (level === 2 || level === 3) headings.push({ id, text, level })
  }
  return headings
}
