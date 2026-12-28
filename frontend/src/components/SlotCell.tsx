import { formatSlotParts } from '../customers/formatServiceRequest'

/** A slot shown in a table, with the date and time kept on separate lines. */
export function SlotCell({ value }: { value: string }) {
  const [datePart, timePart = '00:00:00'] = value.split('T')
  const { date, time } = formatSlotParts(datePart, timePart)

  return (
    <div className="slot-cell">
      <span>{date}</span>
      <span className="field-hint">{time}</span>
    </div>
  )
}
