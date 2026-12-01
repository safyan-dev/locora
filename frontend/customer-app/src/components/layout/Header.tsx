import { NavLink } from 'react-router-dom'
import { useApiHealth } from '../../hooks/useApiHealth'
import { routes } from '../../app/router/routes'

const navigation = [
  { to: routes.home, label: 'Home' },
  { to: routes.merchants, label: 'Merchants' },
  { to: routes.catalog, label: 'Catalog' },
  { to: routes.orders, label: 'Orders' },
] as const

export function Header() {
  const health = useApiHealth()

  return (
    <header className="app-header">
      <span className="app-brand">Locora</span>

      <nav className="app-nav">
        {navigation.map((item) => (
          <NavLink key={item.to} to={item.to} end={item.to === routes.home}>
            {item.label}
          </NavLink>
        ))}
      </nav>

      <span className={`health health--${health.status}`}>
        {health.status === 'loading' && 'Checking gateway…'}
        {health.status === 'ok' && 'Gateway connected'}
        {health.status === 'error' && `Gateway unreachable: ${health.message}`}
      </span>
    </header>
  )
}
