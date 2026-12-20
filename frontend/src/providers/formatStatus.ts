export function formatStatus(status: string): string {
  if (status === 'PendingVerification') {
    return 'Pending verification'
  }

  return status
}
