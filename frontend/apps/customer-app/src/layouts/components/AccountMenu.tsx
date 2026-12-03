import { ClipboardList, LogOut, UserRound } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '@locora/auth'
import {
  Avatar,
  AvatarFallback,
  Button,
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@locora/ui'
import { routes } from '@/app/router/routes'

export function AccountMenu() {
  const { isAuthenticated, subject, roles, signOut } = useAuth()
  const navigate = useNavigate()

  if (!isAuthenticated) {
    return (
      <Button
        size="icon"
        variant="ghost"
        onClick={() => void navigate(routes.login)}
        aria-label="Sign in"
      >
        <UserRound className="size-5" />
      </Button>
    )
  }

  const initials = subject ? subject.slice(0, 2).toUpperCase() : '?'

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button
          size="icon"
          variant="ghost"
          className="rounded-full"
          aria-label="Account menu"
        >
          <Avatar className="size-8">
            <AvatarFallback className="text-xs">{initials}</AvatarFallback>
          </Avatar>
        </Button>
      </DropdownMenuTrigger>

      <DropdownMenuContent align="end" className="w-56">
        <DropdownMenuLabel>
          <span className="block truncate font-medium">{subject}</span>
          <span className="block text-xs font-normal text-muted-foreground">
            {roles.join(', ') || 'No role'}
          </span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem onClick={() => void navigate(routes.orders)}>
          <ClipboardList className="size-4" />
          My orders
        </DropdownMenuItem>
        <DropdownMenuItem onClick={() => void navigate(routes.cart)}>
          <UserRound className="size-4" />
          My cart
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        <DropdownMenuItem
          onClick={() => {
            signOut()
            // Signed-out shoppers return to the storefront, not a dead-end login page.
            void navigate(routes.home)
          }}
        >
          <LogOut className="size-4" />
          Sign out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
