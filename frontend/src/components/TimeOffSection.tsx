import { useState, type FormEvent } from 'react'
import type { TimeOff } from '../api/availabilityApi'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { DataTable } from './DataTable'
import { TimeOffDialog, type TimeOffForm } from './TimeOffDialog'

const emptyTimeOffForm: TimeOffForm = { startsAt: '', endsAt: '', reason: '' }

interface TimeOffSectionProps {
  timeOff: TimeOff[]
  isSaving: boolean
  error: string
  statusMessage: string
  onAdd: (form: TimeOffForm) => Promise<boolean>
  onRemove: (timeOffId: number) => Promise<boolean>
  onClearMessages: () => void
}

export function TimeOffSection({
  timeOff,
  isSaving,
  error,
  statusMessage,
  onAdd,
  onRemove,
  onClearMessages,
}: TimeOffSectionProps) {
  const [timeOffForm, setTimeOffForm] = useState(emptyTimeOffForm)
  const [isDialogOpen, setIsDialogOpen] = useState(false)

  function openDialog() {
    onClearMessages()
    setTimeOffForm(emptyTimeOffForm)
    setIsDialogOpen(true)
  }

  function closeDialog() {
    setIsDialogOpen(false)
    setTimeOffForm(emptyTimeOffForm)
    onClearMessages()
  }

  async function handleAdd(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (await onAdd(timeOffForm)) {
      setTimeOffForm(emptyTimeOffForm)
      setIsDialogOpen(false)
    }
  }

  return (
    <>
      <section className="workspace-card">
        <div className="section-heading">
          <h2>Time off</h2>
          <button type="button" onClick={openDialog}>
            Add time off
          </button>
        </div>

        <DataTable
          columns={[
            { key: 'from', header: 'From', render: (block) => formatLocalDateTime(block.startsAt) },
            { key: 'until', header: 'Until', render: (block) => formatLocalDateTime(block.endsAt) },
            { key: 'reason', header: 'Reason', render: (block) => block.reason || '—' },
          ]}
          rows={timeOff}
          getRowId={(block) => block.id}
          emptyMessage="No upcoming time off."
          actionsLabel={() => 'Time off actions'}
          getRowActions={(block) => [
            {
              id: 'remove',
              label: 'Remove',
              tone: 'danger',
              onSelect: () => void onRemove(block.id),
            },
          ]}
        />

        {isDialogOpen ? (
          <TimeOffDialog
            form={timeOffForm}
            onChange={setTimeOffForm}
            isSaving={isSaving}
            error={error}
            onSubmit={handleAdd}
            onCancel={closeDialog}
          />
        ) : null}
      </section>

      {error && !isDialogOpen ? <p className="form-error" role="alert">{error}</p> : null}
      {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
    </>
  )
}
