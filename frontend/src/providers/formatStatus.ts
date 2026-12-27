const STATUS_LABELS: Record<string, string> = {
  PendingVerification: 'Pending verification',
  Matching: 'Finding a provider',
  NoProviderFound: 'No provider found',
  InProgress: 'In progress',
  Unpaid: 'Unpaid',
  Paid: 'Paid',
}

export function formatStatus(status: string | undefined): string {
  if (!status) {
    return 'No profile yet'
  }

  return STATUS_LABELS[status] ?? status
}
