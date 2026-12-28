import { useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

interface NavItem {
  to: string
  label: string
  children?: NavItem[]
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
          {navItems.map((item) =>
            item.children ? (
              <NavGroup key={item.to} item={item} />
            ) : (
              <NavLink
                key={item.label}
                to={item.to}
                className={({ isActive }) => (isActive ? 'sidebar-link sidebar-link-active' : 'sidebar-link')}
              >
                {item.label}
              </NavLink>
            ),
          )}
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

function NavGroup({ item }: { item: NavItem }) {
  const { pathname } = useLocation()
  const isInSection = pathname === item.to || pathname.startsWith(`${item.to}/`)
  // Open while the current page is inside the group, unless the user toggled it by hand.
  const [manualOpen, setManualOpen] = useState<boolean | null>(null)
  const isOpen = manualOpen ?? isInSection

  return (
    <div className="sidebar-group">
      <button
        type="button"
        className="sidebar-link sidebar-group-toggle"
        aria-expanded={isOpen}
        onClick={() => setManualOpen(!isOpen)}
      >
        {item.label}
        <span className={isOpen ? 'sidebar-chevron sidebar-chevron-open' : 'sidebar-chevron'} aria-hidden="true" />
      </button>
      {isOpen ? (
        <div className="sidebar-subnav">
          {item.children?.map((child) => (
            <NavLink
              key={child.to}
              to={child.to}
              className={({ isActive }) => (isActive ? 'sidebar-sublink sidebar-sublink-active' : 'sidebar-sublink')}
            >
              {child.label}
            </NavLink>
          ))}
        </div>
      ) : null}
    </div>
  )
}

function getNavItems(role: string): NavItem[] {
  if (role === 'Provider') {
    return [
      { to: '/dashboard', label: 'Dashboard' },
      { to: '/offers', label: 'Incoming requests' },
      { to: '/jobs', label: 'My jobs' },
      {
        to: '/availability',
        label: 'Availability',
        children: [
          { to: '/availability/weekly', label: 'Weekly availability' },
          { to: '/availability/time-off', label: 'Time off' },
        ],
      },
      { to: '/profile', label: 'My profile' },
    ]
  }

  if (role === 'Admin') {
    return [
      { to: '/dashboard', label: 'Dashboard' },
      { to: '/customers', label: 'Customers' },
      { to: '/providers', label: 'Service providers' },
      {
        to: '/catalogue',
        label: 'Services',
        children: [
          { to: '/catalogue/services', label: 'Service Catalogue' },
          { to: '/catalogue/categories', label: 'Service Category' },
        ],
      },
      { to: '/admin/requests', label: 'Requests' },
      { to: '/admin/bookings', label: 'Bookings' },
      { to: '/unpaid-jobs', label: 'Unpaid jobs' },
      { to: '/account', label: 'My profile' },
    ]
  }

  return [
    { to: '/dashboard', label: 'Dashboard' },
    { to: '/requests', label: 'My requests' },
    { to: '/bookings', label: 'My bookings' },
    { to: '/account', label: 'My profile' },
  ]
}
