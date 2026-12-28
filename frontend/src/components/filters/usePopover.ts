import { useEffect, useLayoutEffect, useRef, useState, type FocusEvent } from 'react'

const VIEWPORT_MARGIN_PX = 16

export function usePopover() {
  const [isOpen, setIsOpen] = useState(false)
  const [isAlignedRight, setIsAlignedRight] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const menuRef = useRef<HTMLDivElement>(null)

  useLayoutEffect(() => {
    if (!isOpen || !containerRef.current || !menuRef.current) {
      return
    }
    const left = containerRef.current.getBoundingClientRect().left
    setIsAlignedRight(left + menuRef.current.offsetWidth > window.innerWidth - VIEWPORT_MARGIN_PX)
  }, [isOpen])

  useEffect(() => {
    if (!isOpen) {
      return
    }

    function handlePointerDown(event: MouseEvent) {
      if (!containerRef.current?.contains(event.target as Node)) {
        setIsOpen(false)
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        setIsOpen(false)
        triggerRef.current?.focus()
      }
    }

    document.addEventListener('mousedown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('mousedown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [isOpen])

  function handleBlur(event: FocusEvent<HTMLDivElement>) {
    if (event.relatedTarget && !containerRef.current?.contains(event.relatedTarget)) {
      setIsOpen(false)
    }
  }

  return {
    isOpen,
    containerRef,
    triggerRef,
    menuRef,
    menuClassName: isAlignedRight ? 'filter-menu filter-menu-right' : 'filter-menu',
    handleBlur,
    toggle: () => setIsOpen((current) => !current),
    close: () => {
      setIsOpen(false)
      triggerRef.current?.focus()
    },
  }
}
