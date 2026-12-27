import { useCallback, useEffect, useState } from 'react'
import { api } from '../api.js'
import { fullLabel, timeLabel } from '../time.js'

export default function Sessions({ student, zone, onRated }) {
  const [sessions, setSessions] = useState([])
  const [error, setError] = useState('')

  const load = useCallback(() =>
    api.get(`/sessions?studentId=${student.id}`).then(setSessions).catch((e) => setError(e.message)),
  [student.id])

  useEffect(() => { load() }, [load])

  async function act(path, body) {
    setError('')
    try { await api.post(path, body); await load(); onRated() }
    catch (e) { setError(e.message) }
  }

  return (
    <section>
      {error && <p className="error">{error}</p>}
      {sessions.length === 0 && <p>No sessions yet.</p>}
      {sessions.map((s) => {
        const ended = new Date(s.endUtc) <= new Date()
        const upcoming = new Date(s.startUtc) > new Date()
        return (
          <div className="card" key={s.id}>
            <h3>{s.subjectName} with {s.tutorName}</h3>
            <p>{fullLabel(s.startUtc, zone)} – {timeLabel(s.endUtc, zone)} <span className="muted">({zone})</span></p>
            <p className="muted">Tutor's time: {fullLabel(s.startUtc, s.tutorTimeZoneId)} ({s.tutorTimeZoneId})</p>
            <p>Status: <strong>{s.status}</strong></p>
            {s.status === 'Scheduled' && upcoming &&
              <button onClick={() => confirm('Cancel this session?') && act(`/sessions/${s.id}/cancel`)}>Cancel</button>}
            {s.status === 'Scheduled' && ended &&
              <button onClick={() => act(`/sessions/${s.id}/complete`)}>Mark completed</button>}
            {s.status === 'Completed' && (s.stars
              ? <p>{'★'.repeat(s.stars)}{'☆'.repeat(5 - s.stars)} {s.comment}</p>
              : <RatingForm onSave={(rating) => act(`/sessions/${s.id}/rating`, rating)} />)}
          </div>
        )
      })}
    </section>
  )
}

function RatingForm({ onSave }) {
  const [stars, setStars] = useState(5)
  const [comment, setComment] = useState('')
  return (
    <form className="bar" onSubmit={(e) => { e.preventDefault(); onSave({ stars, comment }) }}>
      <select value={stars} onChange={(e) => setStars(Number(e.target.value))}>
        {[5, 4, 3, 2, 1].map((n) => <option key={n} value={n}>{n} ★</option>)}
      </select>
      <input placeholder="Comment (optional)" value={comment} onChange={(e) => setComment(e.target.value)} />
      <button>Rate</button>
    </form>
  )
}
