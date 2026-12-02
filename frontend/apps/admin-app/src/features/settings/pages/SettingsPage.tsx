import { Link, useNavigate } from 'react-router-dom'
import { KeyRound, LogOut, Monitor, Store, UserRound } from 'lucide-react'
import { useAuth, Roles } from '@locora/auth'
import { Badge, Button, PageHeader } from '@locora/ui'
import { routes } from '@/app/router/routes'

export function SettingsPage() {
  const { subject, roles, isAuthenticated, signOut } = useAuth()
  const navigate = useNavigate()

  return (
    <>
      <PageHeader
        title="Settings"
        description="Your session and workspace. Profile editing is handled by the identity provider."
      />

      <div className="grid max-w-4xl gap-4 lg:grid-cols-2">
        <section className="rounded-card border border-border bg-card">
          <h2 className="border-b border-border px-5 py-3 text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            Session
          </h2>

          <dl className="divide-y divide-border">
            <div className="flex items-start justify-between gap-4 px-5 py-3">
              <dt className="flex items-center gap-2 text-sm text-muted-foreground">
                <UserRound className="size-4" aria-hidden />
                Subject
              </dt>
              <dd className="max-w-56 truncate text-sm font-medium">{subject ?? 'Not signed in'}</dd>
            </div>

            <div className="flex items-start justify-between gap-4 px-5 py-3">
              <dt className="flex items-center gap-2 text-sm text-muted-foreground">
                <KeyRound className="size-4" aria-hidden />
                Roles
              </dt>
              <dd className="flex flex-wrap justify-end gap-1">
                {roles.length > 0 ? (
                  roles.map((role) => (
                    <Badge key={role} variant="secondary">
                      {role}
                    </Badge>
                  ))
                ) : (
                  <span className="text-sm text-muted-foreground">None</span>
                )}
              </dd>
            </div>

            <div className="flex items-start justify-between gap-4 px-5 py-3">
              <dt className="flex items-center gap-2 text-sm text-muted-foreground">
                <Monitor className="size-4" aria-hidden />
                Environment
              </dt>
              <dd className="text-sm font-medium">
                {import.meta.env.PROD ? 'Production' : 'Development'}
              </dd>
            </div>
          </dl>

          <div className="border-t border-border p-4">
            <Button
              variant="outline"
              disabled={!isAuthenticated}
              onClick={() => {
                signOut()
                void navigate(routes.login)
              }}
            >
              <LogOut className="size-4" />
              Sign out
            </Button>
          </div>
        </section>

        <section className="rounded-card border border-border bg-card p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            Workspace
          </h2>
          <p className="mt-3 text-sm text-muted-foreground">
            Locora Admin is the operations console for merchants and couriers. What you can see
            and change is decided by the role on your token; the services enforce the same rules,
            so the interface never grants more than the API allows.
          </p>

          <div className="mt-4 rounded-md border border-border bg-muted/40 p-3 text-sm">
            <p className="font-medium">Manage your merchant</p>
            <p className="mt-1 text-muted-foreground">
              Store details, catalog and incoming orders live under Merchants &amp; Stores.
            </p>
            <Button size="sm" variant="outline" asChild className="mt-3">
              <Link to={routes.merchants}>
                <Store className="size-4" />
                Go to merchants
              </Link>
            </Button>
          </div>

          {!isAuthenticated || !roles.includes(Roles.Merchant) ? (
            <p className="mt-4 text-xs text-muted-foreground">
              Sign in with a merchant role to manage a store.
            </p>
          ) : null}
        </section>
      </div>
    </>
  )
}
