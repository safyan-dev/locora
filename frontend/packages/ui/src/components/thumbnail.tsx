import { useEffect, useState } from 'react'
import { ImageOff } from 'lucide-react'
import { cn } from '@locora/utils'

interface ThumbnailProps {
  src: string | null | undefined
  alt: string
  /** Extra classes for the wrapper; the image always fills it. */
  className?: string | undefined
  /** Decorative context: the parent already names the item, so alt can be empty. */
  decorative?: boolean
}

/**
 * Product/merchant image with a real fallback. Images fail for reasons the UI cannot control
 * (dead URL, offline), so a broken image never leaves a torn box in the layout.
 *
 * The image paints as soon as the browser decodes it. It is deliberately not gated behind an
 * opacity transition: the muted wrapper already holds the space, and hiding the element only
 * risks it staying invisible when onLoad fires before React attaches the handler.
 */
export function Thumbnail({ src, alt, className, decorative = false }: ThumbnailProps) {
  const [failed, setFailed] = useState(false)

  // A new src may resolve where the previous one failed.
  useEffect(() => {
    setFailed(false)
  }, [src])

  if (!src || failed) {
    return (
      <div
        className={cn('flex items-center justify-center bg-muted text-muted-foreground', className)}
        aria-hidden={decorative || undefined}
        role={decorative ? undefined : 'img'}
        aria-label={decorative ? undefined : alt}
      >
        <ImageOff className="size-5" aria-hidden />
      </div>
    )
  }

  return (
    <div className={cn('overflow-hidden bg-muted', className)}>
      <img
        src={src}
        alt={decorative ? '' : alt}
        loading="lazy"
        decoding="async"
        onError={() => setFailed(true)}
        className="size-full object-cover"
      />
    </div>
  )
}
