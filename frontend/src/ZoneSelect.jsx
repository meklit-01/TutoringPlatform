import { allZones } from './time.js'

export default function ZoneSelect({ value, onChange }) {
  return (
    <select value={value} onChange={(e) => onChange(e.target.value)}>
      {!allZones.includes(value) && <option>{value}</option>}
      {allZones.map((z) => <option key={z}>{z}</option>)}
    </select>
  )
}
