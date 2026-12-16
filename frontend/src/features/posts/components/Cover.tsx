import { useMemo } from 'react'
import { cn } from '@/lib/cn'
import { coverHeight, coverWidth, engrave } from '../guilloche'

export function Cover({ seed, className }: { seed: string; className?: string }) {
  const engraving = useMemo(() => engrave(seed), [seed])

  return (
    <svg
      viewBox={`0 0 ${coverWidth} ${coverHeight}`}
      preserveAspectRatio="xMidYMid slice"
      aria-hidden="true"
      focusable="false"
      className={cn('bg-surface border-rule block h-auto w-full border', className)}
    >
      <g fill="none" stroke="var(--engrave)" strokeWidth="0.6" opacity="0.55">
        {engraving.waves.map((path, index) => (
          <path key={index} d={path} />
        ))}
      </g>
      {engraving.rosettes.map((rosette, index) => (
        <path
          key={index}
          d={rosette.path}
          fill="none"
          stroke={rosette.accent ? 'var(--accent)' : 'var(--engrave)'}
          strokeWidth={rosette.accent ? 0.7 : 0.55}
          opacity={rosette.accent ? 0.85 : 0.9}
        />
      ))}
      <rect
        x="8"
        y="8"
        width={coverWidth - 16}
        height={coverHeight - 16}
        fill="none"
        stroke="var(--engrave)"
        strokeWidth="0.5"
        opacity="0.6"
      />
    </svg>
  )
}
