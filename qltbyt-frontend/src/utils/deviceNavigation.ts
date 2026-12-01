export function deviceListUrl(state: unknown): string {
  if (state && typeof state === 'object' && 'deviceListUrl' in state) {
    const url = state.deviceListUrl;
    if (typeof url === 'string' && (url === '/devices' || url.startsWith('/devices?'))) {
      return url;
    }
  }
  return '/devices';
}
