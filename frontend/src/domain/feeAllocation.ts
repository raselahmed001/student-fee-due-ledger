// Works in hundredths of a percent so that an exact half is not lost to floating-point error.
export function calculateDiscount(totalFee: number, discountPercent: number): number {
  return Math.floor((totalFee * Math.round(discountPercent * 100) + 5000) / 10000)
}

export function allocateDiscount(fees: number[], totalDiscount: number): number[] {
  const totalFee = fees.reduce((sum, fee) => sum + fee, 0)
  if (!totalFee || !totalDiscount) return fees.map(() => 0)

  const shares = fees.map((fee, index) => {
    const product = totalDiscount * fee
    const remainder = product % totalFee
    return { index, amount: (product - remainder) / totalFee, remainder }
  })
  const result = shares.map((share) => share.amount)
  const left = totalDiscount - result.reduce((sum, value) => sum + value, 0)

  for (const share of [...shares].sort((a, b) => b.remainder - a.remainder || a.index - b.index).slice(0, left)) {
    result[share.index] += 1
  }
  return result
}
