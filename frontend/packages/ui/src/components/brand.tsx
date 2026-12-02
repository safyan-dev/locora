import { cn } from '@locora/utils'

/**
 * The Locora house mark. Inherits currentColor, so it sits on any surface — place it inside a
 * `bg-primary text-primary-foreground` chip for the filled logo, or render it bare on inverse
 * planes. The single source for this path: inline copies are how logo variants drift.
 */
export function BrandMark({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 24 24" className={cn('size-4', className)} aria-hidden>
      <path
        d="M4 10.5 12 4l8 6.5V20a1 1 0 0 1-1 1h-4.5v-6h-5v6H5a1 1 0 0 1-1-1v-9.5Z"
        fill="currentColor"
      />
    </svg>
  )
}

interface BrandLockupProps {
  /** Wordmark text, e.g. "Locora" or "Locora Admin". Omit for the icon-only logo. */
  title?: string | undefined
  className?: string | undefined
}

/** Filled logo: the house mark on its brand chip, with an optional wordmark at the standard size. */
export function BrandLockup({ title, className }: BrandLockupProps) {
  return (
    <span className={cn('flex items-center gap-2', className)}>
      <span
        aria-hidden
        className="flex size-8 shrink-0 items-center justify-center rounded-control bg-primary text-primary-foreground"
      >
        <BrandMark />
      </span>
      {title ? <span className="text-lg font-bold tracking-tight">{title}</span> : null}
    </span>
  )
}
