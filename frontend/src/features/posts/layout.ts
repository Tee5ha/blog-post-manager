export function gridSpans(count: number): number[] {
  const rows: number[] = []
  let remaining = count
  while (remaining > 0) {
    const size = Math.min(rows.length % 2 === 0 ? 2 : 3, remaining)
    rows.push(size)
    remaining -= size
  }
  if (rows.length > 1 && rows.at(-1) === 1) {
    rows.pop()
    const last = rows.length - 1
    if (rows[last] === 2) rows[last] = 3
    else rows.splice(last, 1, 2, 2)
  }
  return rows.flatMap((size) => Array.from({ length: size }, () => (size === 3 ? 2 : 3)))
}
