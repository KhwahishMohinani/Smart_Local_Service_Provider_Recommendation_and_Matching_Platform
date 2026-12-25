interface RequiredLabelProps {
  children: string
}

export function RequiredLabel({ children }: RequiredLabelProps) {
  return (
    <span>
      {children}
      <span className="required-mark" aria-hidden="true">
        *
      </span>
    </span>
  )
}
