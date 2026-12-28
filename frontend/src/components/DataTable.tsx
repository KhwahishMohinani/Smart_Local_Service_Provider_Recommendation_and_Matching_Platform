import type { MouseEvent, ReactNode } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { RowActionsMenu, type RowAction } from './RowActionsMenu'

const ROW_CLICK_IGNORE = 'a, button, input, select, textarea, label, [role="menu"], .row-actions'

export interface DataTableColumn<T> {
  key: string
  header: string
  render: (row: T) => ReactNode
  align?: 'left' | 'right'
}

export interface DataTableProps<T> {
  columns: DataTableColumn<T>[]
  rows: T[]
  getRowId: (row: T) => string | number
  emptyMessage: string
  getRowActions?: (row: T) => RowAction[]
  actionsLabel?: (row: T) => string
  /** Makes each row open this page. The first column becomes a link to it. */
  getRowHref?: (row: T) => string
  /** Navigation state sent along when a row is opened. */
  rowLinkState?: unknown
}

export function DataTable<T>({
  columns,
  rows,
  getRowId,
  emptyMessage,
  getRowActions,
  actionsLabel,
  getRowHref,
  rowLinkState,
}: DataTableProps<T>) {
  const navigate = useNavigate()
  const showActions = Boolean(getRowActions)

  if (rows.length === 0) {
    return <p className="table-empty">{emptyMessage}</p>
  }

  function openRow(event: MouseEvent<HTMLTableRowElement>, href: string) {
    if ((event.target as Element).closest(ROW_CLICK_IGNORE) || window.getSelection()?.toString()) {
      return
    }

    if (event.ctrlKey || event.metaKey) {
      window.open(href, '_blank', 'noopener')
      return
    }

    navigate(href, { state: rowLinkState })
  }

  return (
    <div className="data-table-wrap">
      <table className={getRowHref ? 'data-table data-table-linked' : 'data-table'}>
        <thead>
          <tr>
            {columns.map((column) => (
              <th key={column.key} className={column.align === 'right' ? 'data-table-align-right' : undefined}>
                {column.header}
              </th>
            ))}
            {showActions ? <th className="data-table-actions-heading">Actions</th> : null}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => {
            const rowId = getRowId(row)
            const actions = getRowActions?.(row) ?? []
            const href = getRowHref?.(row)

            return (
              <tr key={rowId} onClick={href ? (event) => openRow(event, href) : undefined}>
                {columns.map((column, index) => (
                  <td key={column.key} className={column.align === 'right' ? 'data-table-align-right' : undefined}>
                    {href && index === 0 ? (
                      <Link className="data-table-row-link" to={href} state={rowLinkState}>
                        {column.render(row)}
                      </Link>
                    ) : (
                      column.render(row)
                    )}
                  </td>
                ))}
                {showActions ? (
                  <td className="data-table-actions">
                    {actions.length > 0 ? (
                      <RowActionsMenu
                        label={actionsLabel?.(row) ?? 'Open row actions'}
                        actions={actions}
                      />
                    ) : null}
                  </td>
                ) : null}
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
