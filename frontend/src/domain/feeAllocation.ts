export function allocateDiscount(fees: number[], totalDiscount: number): number[] {
  const totalFee = fees.reduce((sum, fee) => sum + fee, 0)
  if (!totalFee || !totalDiscount) return fees.map(() => 0)

  const shares = fees.map((fee, index) => {
    const exact = totalDiscount * fee / totalFee
    const amount = Math.floor(exact)
    return { index, amount, remainder: exact - amount }
  })
  const result = shares.map((share) => share.amount)
  const left = totalDiscount - result.reduce((sum, value) => sum + value, 0)

  for (const share of [...shares].sort((a, b) => b.remainder - a.remainder || a.index - b.index).slice(0, left)) {
    result[share.index] += 1
  }
  return result
}
