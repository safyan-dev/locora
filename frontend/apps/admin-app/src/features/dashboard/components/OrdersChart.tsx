import type { ChartPoint } from './ordersChartData'

const WIDTH = 560
const HEIGHT = 200
const PADDING_X = 10
const PADDING_TOP = 14
const PADDING_BOTTOM = 8

export function OrdersChart({ points }: { points: ChartPoint[] }) {
  // Headroom keeps the peak off the frame edge and gives the axis a round ceiling.
  const peak = Math.max(1, ...points.map((point) => point.value))
  const max = Math.ceil(peak * 1.25)
  const stepX = (WIDTH - PADDING_X * 2) / Math.max(1, points.length - 1)

  const plotHeight = HEIGHT - PADDING_TOP - PADDING_BOTTOM
  const baseline = HEIGHT - PADDING_BOTTOM

  const coords = points.map((point, index) => ({
    x: PADDING_X + index * stepX,
    y: PADDING_TOP + plotHeight - (point.value / max) * plotHeight,
  }))

  const line = coords.map((coord) => `${coord.x},${coord.y}`).join(' ')
  const area = `${PADDING_X},${baseline} ${line} ${WIDTH - PADDING_X},${baseline}`
  const total = points.reduce((sum, point) => sum + point.value, 0)

  return (
    <div>
      <svg
        viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
        className="h-48 w-full"
        role="img"
        aria-label={`Orders per day over the last seven days: ${points
          .map((point) => `${point.label} ${point.value}`)
          .join(', ')}. ${total} orders in total.`}
      >
        {[0, 0.5, 1].map((ratio) => {
          const y = PADDING_TOP + plotHeight - ratio * plotHeight

          return (
            <g key={ratio}>
              <line
                x1={PADDING_X}
                x2={WIDTH - PADDING_X}
                y1={y}
                y2={y}
                className="stroke-border"
                strokeDasharray={ratio === 0 ? undefined : '3 4'}
                strokeWidth="1"
              />
              <text
                x={WIDTH - PADDING_X}
                y={y - 4}
                textAnchor="end"
                className="fill-muted-foreground text-2xs"
              >
                {Math.round(ratio * max)}
              </text>
            </g>
          )
        })}

        <polygon points={area} className="fill-primary/10" />
        <polyline
          points={line}
          fill="none"
          className="stroke-primary"
          strokeWidth="2"
          strokeLinejoin="round"
          strokeLinecap="round"
        />

        {coords.map((coord, index) => (
          <circle key={index} cx={coord.x} cy={coord.y} r="3" className="fill-primary" />
        ))}
      </svg>

      <div className="mt-1 flex justify-between px-1 text-xs text-muted-foreground">
        {points.map((point) => (
          <span key={point.label}>{point.label}</span>
        ))}
      </div>
    </div>
  )
}
