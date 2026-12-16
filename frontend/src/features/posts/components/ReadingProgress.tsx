import { useEffect, useRef } from 'react'

export function ReadingProgress({ targetId }: { targetId: string }) {
  const barRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    let frame = 0
    const update = () => {
      frame = 0
      const target = document.getElementById(targetId)
      const bar = barRef.current
      if (!target || !bar) return
      const rect = target.getBoundingClientRect()
      const total = rect.height - window.innerHeight
      const progress = total <= 0 ? 1 : Math.min(1, Math.max(0, -rect.top / total))
      bar.style.transform = `scaleX(${progress})`
    }
    const schedule = () => {
      frame ||= requestAnimationFrame(update)
    }
    update()
    window.addEventListener('scroll', schedule, { passive: true })
    window.addEventListener('resize', schedule)
    return () => {
      cancelAnimationFrame(frame)
      window.removeEventListener('scroll', schedule)
      window.removeEventListener('resize', schedule)
    }
  }, [targetId])

  return (
    <div aria-hidden="true" className="fixed inset-x-0 top-0 z-30 h-[3px]">
      <div ref={barRef} className="bg-accent h-full origin-left" style={{ transform: 'scaleX(0)' }} />
    </div>
  )
}
