import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

interface NavItem {
  to: string
  label: string
}

export function AppLayout() {
  const { user, logout } = useAuth()

  if (!user) {
    return null
  }

  const navItems = getNavItems(user.role)

  return (
    <div className="app-shell">
      <aside className="app-sidebar">
        <div className="sidebar-brand">
          <p className="eyebrow">Smart Local Service</p>
          <strong>Find · Book · Trust</strong>
        </div>

        <nav className="sidebar-nav" aria-label="Workspace">
          {navItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/requests'}
              className={({ isActive }) => (isActive ? 'sidebar-link sidebar-link-active' : 'sidebar-link')}
            >
              {item.label}
            </NavLink>
          ))}
        </nav>

        <button type="button" className="secondary-button sidebar-logout" onClick={logout}>
          Logout
        </button>
      </aside>

      <div className="app-main">
        <header className="app-topbar">
          <p className="topbar-role">{user.role}</p>
          <p className="topbar-user">{user.fullName}</p>
        </header>
        <Outlet />
      </div>
    </div>
  )
}

function getNavItems(role: string): NavItem[] {
  if (role === 'Provider') {
    return [
      { to: '/dashboard', label: 'Dashboard' },
      { to: '/offers', label: 'Incoming requests' },
      { to: '/jobs', label: 'My jobs' },
      { to: '/availability', label: 'Availability' },
      { to: '/profile', label: 'My Profile' },
    ]
  }

  if (role === 'Admin') {
    return [
      { to: '/dashboard', label: 'Dashboard' },
      { to: '/providers', label: 'Service providers' },
      { to: '/catalogue', label: 'Services' },
    ]
  }

  return [
    { to: '/dashboard', label: 'Dashboard' },
    { to: '/requests/new', label: 'Request a service' },
    { to: '/requests', label: 'My requests' },
    { to: '/bookings', label: 'My bookings' },
  ]
}
