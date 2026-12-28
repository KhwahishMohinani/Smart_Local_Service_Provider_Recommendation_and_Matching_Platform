import { useState } from 'react'
import { DataTable, type DataTableProps } from '../DataTable'
import { TableFilterBar } from './TableFilterBar'
import { filterRows, hasFilterValue, type FilterValues, type RowFilter } from './tableFilters'

interface FilteredDataTableProps<T> extends DataTableProps<T> {
  filters: readonly RowFilter<T>[]
}

/** A table whose rows are all loaded, so filtering happens in the browser. */
export function FilteredDataTable<T>({ filters, rows, emptyMessage, ...tableProps }: FilteredDataTableProps<T>) {
  const [values, setValues] = useState<FilterValues>({})
  const visibleRows = filterRows(rows, filters, values)
  const isFiltered = filters.some((filter) => hasFilterValue(filter, values))

  return (
    <>
      {rows.length > 0 || isFiltered ? (
        <TableFilterBar
          filters={filters}
          values={values}
          onChange={(changes) => setValues((current) => ({ ...current, ...changes }))}
          onClear={() => setValues({})}
        />
      ) : null}
      <DataTable
        {...tableProps}
        rows={visibleRows}
        emptyMessage={isFiltered && rows.length > 0 ? 'No results match these filters.' : emptyMessage}
      />
    </>
  )
}
