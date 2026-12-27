export function formatStatus(status: string | undefined): string {
  if (!status) {
    return 'No profile yet'
  }

  if (status === 'PendingVerification') {
    return 'Pending verification'
  }

  return status
}
