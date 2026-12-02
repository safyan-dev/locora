import { Compass } from 'lucide-react'
import { Link } from 'react-router-dom'
import { EmptyState, PageHeader } from '@locora/ui'
import { routes } from '@/app/router/routes'

export function NotFoundPage() {
  return (
    <>
      <PageHeader title="Page not found" />
      <EmptyState
        icon={Compass}
        title="This page does not exist"
        description="The address may be mistyped, or the page has moved."
      />
      <p className="text-sm text-muted-foreground">
        Go back to the{' '}
        <Link to={routes.dashboard} className="font-medium text-primary hover:underline">
          dashboard
        </Link>{' '}
        or use the sidebar to find what you need.
      </p>
    </>
  )
}
