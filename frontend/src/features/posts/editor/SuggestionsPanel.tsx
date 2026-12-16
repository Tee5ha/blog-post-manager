import type { ContentSuggestions } from '@/lib/api/types'
import { Button } from '@/components/ui/button'

interface SuggestionsPanelProps {
  suggestions: ContentSuggestions
  currentTags: string[]
  onUseTitle: (title: string) => void
  onUseExcerpt: (excerpt: string) => void
  onAddTag: (tag: string) => void
  onDismiss: () => void
}

const sourceLabels: Record<string, string> = {
  llm: 'Suggested by the AI writing assistant. Check them before you use them.',
  heuristic: 'Suggested from your own text using simple rules.',
}

export function SuggestionsPanel(props: SuggestionsPanelProps) {
  const { suggestions } = props
  return (
    <section aria-labelledby="suggestions-heading" className="border-accent bg-surface border-l-2 p-4">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h2 id="suggestions-heading" className="font-serif text-lg font-semibold">
            Suggestions
          </h2>
          <p className="text-muted text-xs">{sourceLabels[suggestions.source] ?? sourceLabels.heuristic}</p>
        </div>
        <Button variant="ghost" size="sm" className="text-sm" onClick={props.onDismiss}>
          Dismiss
        </Button>
      </div>
      <div className="mt-4 grid gap-5 text-sm md:grid-cols-3">
        <div>
          <h3 className="mb-2 font-medium">Titles</h3>
          <ul className="flex flex-col gap-2">
            {suggestions.titleSuggestions.map((title) => (
              <li key={title} className="flex items-start justify-between gap-2">
                <span className="font-serif">{title}</span>
                <Button
                  variant="ghost"
                  className="text-accent shrink-0 text-xs"
                  onClick={() => props.onUseTitle(title)}
                >
                  Use
                </Button>
              </li>
            ))}
          </ul>
        </div>
        <div>
          <h3 className="mb-2 font-medium">Excerpt</h3>
          {suggestions.excerpt ? (
            <>
              <p className="text-muted font-serif leading-relaxed">{suggestions.excerpt}</p>
              <Button
                variant="ghost"
                className="text-accent mt-1 text-xs"
                onClick={() => props.onUseExcerpt(suggestions.excerpt)}
              >
                Use excerpt
              </Button>
            </>
          ) : (
            <p className="text-muted">No excerpt suggested.</p>
          )}
        </div>
        <div>
          <h3 className="mb-2 font-medium">Tags</h3>
          <ul className="flex flex-wrap gap-2">
            {suggestions.tags.map((tag) => {
              const added = props.currentTags.includes(tag)
              return (
                <li key={tag}>
                  <button
                    type="button"
                    disabled={added}
                    onClick={() => props.onAddTag(tag)}
                    className="border-rule hover:border-ink h-7 border px-2 font-mono text-xs disabled:opacity-50"
                  >
                    {added ? `${tag} added` : `Add ${tag}`}
                  </button>
                </li>
              )
            })}
          </ul>
        </div>
      </div>
    </section>
  )
}
