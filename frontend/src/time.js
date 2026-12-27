// The API sends UTC ("...Z"). These helpers only change how it is DISPLAYED.
const format = (iso, timeZone, options) =>
  new Intl.DateTimeFormat('en-GB', { timeZone, ...options }).format(new Date(iso))

export const dayLabel = (iso, zone) =>
  format(iso, zone, { weekday: 'long', day: 'numeric', month: 'short' })

export const timeLabel = (iso, zone) =>
  format(iso, zone, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })

export const fullLabel = (iso, zone) => `${dayLabel(iso, zone)}, ${timeLabel(iso, zone)}`

export const browserZone = Intl.DateTimeFormat().resolvedOptions().timeZone

export const allZones = [...new Set(['UTC', browserZone, ...Intl.supportedValuesOf('timeZone')])].sort()
