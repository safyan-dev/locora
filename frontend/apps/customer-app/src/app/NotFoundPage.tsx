import { Link } from 'react-router-dom'

export function NotFoundPage() {
  return (
    <section className="placeholder">
      <h1>Page not found</h1>
      <p>The route you requested does not exist.</p>
      <Link to="/">Back to home</Link>
    </section>
  )
}
