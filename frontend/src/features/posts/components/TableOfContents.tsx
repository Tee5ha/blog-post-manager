import { useEffect, useState } from 'react'
import { cn } from '@/lib/cn'
import type { Heading } from '../markdown'

export function TableOfContents({ headings }: { headings: Heading[] }) {
  const [active, setActive] = useState<string | null>(null)

  useEffect(() => {
    const elements = headings
      .map((heading) => document.getElementById(heading.id))
      .filter((element): element is HTMLElement => element !== null)
    if (elements.length === 0 || typeof IntersectionObserver === 'undefined') return
    const observer = new IntersectionObserver(
      (entries) => {
        const visible = entries.filter((entry) => entry.isIntersecting)
        if (visible[0]) setActive(visible[0].target.id)
      },
      { rootMargin: '0px 0px -70% 0px' },
    )
    for (const element of elements) observer.observe(element)
    return () => observer.disconnect()
  }, [headings])

  if (headings.length < 2) return null

  return (
    <nav aria-label="In this post" className="text-sm">
      <h2 className="mb-3 font-semibold">In this post</h2>
      <ol className="border-rule flex flex-col gap-2 border-l">
        {headings.map((heading) => (
          <li key={heading.id} className={cn(heading.level === 3 && 'pl-3')}>
            <a
              href={`#${heading.id}`}
              aria-current={active === heading.id ? 'location' : undefined}
              className={cn(
                '-ml-px block border-l-2 py-0.5 pl-3 leading-snug transition-colors',
                active === heading.id
                  ? 'border-accent text-ink'
                  : 'text-muted hover:text-ink border-transparent',
              )}
            >
              {heading.text}
            </a>
          </li>
        ))}
      </ol>
    </nav>
  )
}
