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
        <Link to={routes.home} className="font-medium text-primary hover:underline">
          home page
        </Link>{' '}
        or browse the{' '}
        <Link to={routes.merchants} className="font-medium text-primary hover:underline">
          seller directory
        </Link>
        .
      </p>
    </>
  )
}
