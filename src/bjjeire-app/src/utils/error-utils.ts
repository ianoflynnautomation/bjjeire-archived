export function formatFetchError(error: unknown): string {
  const defaultMessage = 'An unexpected error occurred. Please try again.'

  if (!error) {
    return defaultMessage
  }

  if (error instanceof Error) {
    const message = error.message?.toLowerCase() ?? ''
    const code = (error as { code?: unknown }).code
    if (
      code === 'ERR_NETWORK' ||
      message.includes('failed to fetch') ||
      message.includes('networkerror') ||
      message.includes('network error') ||
      error.name === 'TypeError'
    ) {
      return 'Could not connect to the server. Please check your internet connection and try again.'
    }
    return error.message || defaultMessage
  }

  if (typeof error === 'string') {
    return error
  }

  return defaultMessage
}
