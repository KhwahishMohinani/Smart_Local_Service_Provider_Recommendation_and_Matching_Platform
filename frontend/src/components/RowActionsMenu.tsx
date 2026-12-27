import { useEffect, useId, useLayoutEffect, useRef, useState, type CSSProperties } from 'react'

export interface RowAction {
  id: string
  label: string
  onSelect: () => void
  tone?: 'default' | 'danger'
}

interface RowActionsMenuProps {
  label: string
  actions: RowAction[]
}

const MENU_GAP_PX = 6

export function RowActionsMenu({ label, actions }: RowActionsMenuProps) {
  const [isOpen, setIsOpen] = useState(false)
  const [menuPosition, setMenuPosition] = useState<CSSProperties>({ visibility: 'hidden' })
  const menuId = useId()
  const containerRef = useRef<HTMLDivElement>(null)
  const buttonRef = useRef<HTMLButtonElement>(null)
  const menuRef = useRef<HTMLDivElement>(null)

  // The menu is position: fixed so scrollable table wrappers cannot clip it.
  useLayoutEffect(() => {
    if (!isOpen || !buttonRef.current || !menuRef.current) {
      return
    }

    const buttonRect = buttonRef.current.getBoundingClientRect()
    const menuHeight = menuRef.current.offsetHeight
    const fitsBelow = buttonRect.bottom + MENU_GAP_PX + menuHeight <= window.innerHeight
    setMenuPosition({
      top: fitsBelow ? buttonRect.bottom + MENU_GAP_PX : buttonRect.top - MENU_GAP_PX - menuHeight,
      right: window.innerWidth - buttonRect.right,
    })
  }, [isOpen])

  useEffect(() => {
    if (!isOpen) {
      return
    }

    function close() {
      setIsOpen(false)
    }

    function handlePointerDown(event: MouseEvent) {
      if (!containerRef.current?.contains(event.target as Node)) {
        close()
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        close()
      }
    }

    document.addEventListener('mousedown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)
    window.addEventListener('scroll', close, true)
    window.addEventListener('resize', close)
    return () => {
      document.removeEventListener('mousedown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
      window.removeEventListener('scroll', close, true)
      window.removeEventListener('resize', close)
    }
  }, [isOpen])

  function toggleMenu() {
    setMenuPosition({ visibility: 'hidden' })
    setIsOpen((current) => !current)
  }

  return (
    <div className="row-actions" ref={containerRef}>
      <button
        ref={buttonRef}
        type="button"
        className="icon-button"
        aria-label={label}
        aria-haspopup="menu"
        aria-expanded={isOpen}
        aria-controls={menuId}
        onClick={toggleMenu}
      >
        <span aria-hidden="true">⋯</span>
      </button>
      {isOpen ? (
        <div className="row-actions-menu" id={menuId} role="menu" ref={menuRef} style={menuPosition}>
          {actions.map((action) => (
            <button
              key={action.id}
              type="button"
              role="menuitem"
              className={action.tone === 'danger' ? 'row-actions-item row-actions-item-danger' : 'row-actions-item'}
              onClick={() => {
                setIsOpen(false)
                // The menu item is about to unmount, so dialogs opened here need a stable element to return to.
                buttonRef.current?.focus()
                action.onSelect()
              }}
            >
              {action.label}
            </button>
          ))}
        </div>
      ) : null}
    </div>
  )
}
