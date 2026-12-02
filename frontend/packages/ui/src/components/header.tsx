import type { ReactNode } from 'react'
import { Menu } from 'lucide-react'
import { cn } from '@locora/utils'
import { Button } from './button'

interface HeaderProps {
  onOpenMobileNav: () => void
  left?: ReactNode
  right?: ReactNode
  className?: string | undefined
}

export function Header({ onOpenMobileNav, left, right, className }: HeaderProps) {
  return (
    <header
      className={cn(
        'flex h-14 shrink-0 items-center gap-3 border-b border-border bg-card px-4',
        className,
      )}
    >
      <Button
        size="icon"
        variant="ghost"
        className="md:hidden"
        onClick={onOpenMobileNav}
        aria-label="Open menu"
      >
        <Menu className="size-4" />
      </Button>

      <div className="min-w-0 flex-1">{left}</div>
      <div className="flex items-center gap-2">{right}</div>
    </header>
  )
}
