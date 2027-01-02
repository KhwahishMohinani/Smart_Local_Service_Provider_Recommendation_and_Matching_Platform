import { useState } from 'react'
import { Link } from 'react-router-dom'
import { startProviderBooking, type Booking } from '../../api/bookingApi'
import { StartJobDialog } from '../../components/StartJobDialog'
import { toErrorMessage } from '../../providers/useActionRunner'
import { useToast } from '../../toast/useToast'
import { BookingDetails } from '../BookingDetails'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'

interface NextJobPanelProps {
  token: string
  job: Booking | null
  onJobStarted: (job: Booking) => void
}

export function NextJobPanel({ token, job, onJobStarted }: NextJobPanelProps) {
  const { showSuccess } = useToast()
  const [jobToStart, setJobToStart] = useState<Booking | null>(null)
  const [isStarting, setIsStarting] = useState(false)
  const [startError, setStartError] = useState('')

  function openStartDialog(selectedJob: Booking) {
    setStartError('')
    setJobToStart(selectedJob)
  }

  async function startJob(otp: string) {
    if (!jobToStart) {
      return
    }

    setStartError('')
    setIsStarting(true)
    try {
      onJobStarted(await startProviderBooking(token, jobToStart.id, otp))
      showSuccess('Job started.')
      setJobToStart(null)
    } catch (error) {
      setStartError(toErrorMessage(error, 'The job could not be started.'))
    } finally {
      setIsStarting(false)
    }
  }

  return (
    <DashboardPanel title="Next job" link={{ to: '/jobs', label: 'My jobs' }} isFeatured>
      {job ? (
        <BookingDetails booking={job} counterpartLabel="Customer" counterpartName={job.customerName}>
          <NextJobAction job={job} onStart={() => openStartDialog(job)} />
        </BookingDetails>
      ) : (
        <DashboardEmpty>You have no upcoming jobs.</DashboardEmpty>
      )}
      {jobToStart ? (
        <StartJobDialog
          customerName={jobToStart.customerName}
          isBusy={isStarting}
          error={startError}
          onConfirm={(otp) => void startJob(otp)}
          onCancel={() => {
            if (!isStarting) {
              setJobToStart(null)
            }
          }}
        />
      ) : null}
    </DashboardPanel>
  )
}

function NextJobAction({ job, onStart }: { job: Booking; onStart: () => void }) {
  if (job.status === 'InProgress') {
    return (
      <Link className="secondary-link" to={`/jobs/${job.id}`}>
        Manage this job
      </Link>
    )
  }

  if (job.isStartOtpLocked) {
    return (
      <p className="field-hint">Too many incorrect start codes. This job can no longer be started.</p>
    )
  }

  if (job.isStartWindowOpen) {
    return (
      <div className="action-row">
        <button type="button" onClick={onStart}>
          Start job
        </button>
      </div>
    )
  }

  return (
    <p className="field-hint">
      {job.hasStartWindowClosed
        ? 'The start window has closed. This job will be cancelled.'
        : 'Start opens 15 minutes before the slot.'}
    </p>
  )
}
