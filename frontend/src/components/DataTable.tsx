import type { ReactNode } from 'react'
import { RowActionsMenu, type RowAction } from './RowActionsMenu'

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
}

export function DataTable<T>({
  columns,
  rows,
  getRowId,
  emptyMessage,
  getRowActions,
  actionsLabel,
}: DataTableProps<T>) {
  const showActions = Boolean(getRowActions)

  if (rows.length === 0) {
    return <p className="table-empty">{emptyMessage}</p>
  }

  return (
    <div className="data-table-wrap">
      <table className="data-table">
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

            return (
              <tr key={rowId}>
                {columns.map((column) => (
                  <td key={column.key} className={column.align === 'right' ? 'data-table-align-right' : undefined}>
                    {column.render(row)}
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
