// How to load the bar, e.g. "25 + 25 + 2.5 / side". `null` for a lift with no bar to load (a stack
// machine), "empty bar" when the load is just the bar. The plate maths itself lives on the server.
export function platesLabel(platesPerSide: number[], usesPlates: boolean): string | null {
  if (!usesPlates) return null
  return platesPerSide.length ? `${platesPerSide.join(' + ')} / side` : 'empty bar'
}
