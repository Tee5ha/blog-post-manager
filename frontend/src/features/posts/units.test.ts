import { featuredCount, splitFrontPage } from './layout'
import { ApiError } from '@/lib/api/errors'
import { emptyPost, normalizeTag } from './editor/schema'
import { postFormReducer, validatePost } from './editor/usePostForm'
import { engrave } from './guilloche'
import { extractHeadings } from './markdown'

describe('post form rules', () => {
  it('accepts a valid post and trims it', () => {
    const result = validatePost({ ...emptyPost, title: '  Good title ', content: 'x'.repeat(25) })
    expect('data' in result && result.data.title).toBe('Good title')
  })

  it('rejects bad tags and too many tags', () => {
    const result = validatePost({
      ...emptyPost,
      title: 'Title',
      content: 'x'.repeat(25),
      tags: ['a', 'b', 'c', 'd', 'e', 'f'],
    })
    expect('errors' in result && result.errors.tags).toBeDefined()
  })

  it('normalises tags the same way as the server', () => {
    expect(normalizeTag('  #Central Banks ')).toBe('central-banks')
  })

  it('revalidates a field on change once it has an error', () => {
    const state = {
      baseline: emptyPost,
      values: emptyPost,
      errors: { title: 'Title is required.' },
      submitted: false,
    }
    const next = postFormReducer(state, { type: 'change', field: 'title', value: 'Long enough' })
    expect(next.errors.title).toBeUndefined()
  })
})

describe('markdown headings', () => {
  it('builds ids that match rehype-slug and skips code fences', () => {
    const headings = extractHeadings('## Rates & *yields*\n```\n## not a heading\n```\n### Rates & yields')
    expect(headings).toEqual([
      { id: 'rates--yields', text: 'Rates & yields', level: 2 },
      { id: 'rates--yields-1', text: 'Rates & yields', level: 3 },
    ])
  })
})

describe('guilloche covers', () => {
  it('are deterministic per seed and differ between seeds', () => {
    expect(engrave('a:tag')).toEqual(engrave('a:tag'))
    expect(engrave('a:tag').rosettes[0]?.path).not.toBe(engrave('b:tag').rosettes[0]?.path)
  })
})

describe('ApiError', () => {
  it('maps server field keys to form fields', () => {
    const error = new ApiError(400, { errors: { 'tags[0]': ['Bad tag.'], title: ['Too short.', 'Other.'] } })
    expect(error.fieldErrors).toEqual({ tags: 'Bad tag.', title: 'Too short.' })
  })
})

describe('front page layout', () => {
  it('features the first stories with covers and sets the rest as columns', () => {
    const stories = Array.from({ length: 9 }, (_, index) => index)
    const { featured, columns } = splitFrontPage(stories)
    expect(featured).toEqual(stories.slice(0, featuredCount))
    expect(columns).toEqual(stories.slice(featuredCount))
  })

  it('handles fewer stories than the featured slots', () => {
    expect(splitFrontPage([1])).toEqual({ featured: [1], columns: [] })
  })
})
