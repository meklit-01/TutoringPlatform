import { useCallback, useEffect, useState } from 'react'
import { api } from '../api.js'
import { dayLabel, timeLabel, fullLabel } from '../time.js'

export default function Book({ data, student, zone }) {
  const [subjectId, setSubjectId] = useState('')
  const [tutorId, setTutorId] = useState('')
  const [duration, setDuration] = useState(60)
  const [week, setWeek] = useState(0)
  const [slots, setSlots] = useState(null)
  const [message, setMessage] = useState(null)

  const tutors = data.tutors.filter((t) => !subjectId || t.subjects.some((s) => s.id === Number(subjectId)))
  const tutor = tutors.find((t) => t.id === Number(tutorId)) ?? tutors[0]
  const subject = tutor?.subjects.find((s) => s.id === Number(subjectId)) ?? tutor?.subjects[0]

  const load = useCallback(async () => {
    if (!tutor) return setSlots([])
    try {
      setSlots(await api.get(`/tutors/${tutor.id}/slots?week=${week}&duration=${duration}&studentId=${student.id}`))
    } catch (e) { setMessage({ error: true, text: e.message }); setSlots([]) }
  }, [tutor?.id, week, duration, student.id])

  useEffect(() => { setSlots(null); load() }, [load])

  async function book(slot) {
    if (!confirm(`Book ${subject.name} with ${tutor.name}?\n${fullLabel(slot.startUtc, zone)} (${zone})`)) return
    try {
      await api.post('/sessions', {
        tutorId: tutor.id, studentId: student.id, subjectId: subject.id,
        startUtc: slot.startUtc, durationMinutes: duration,
      })
      setMessage({ text: 'Booked. See the Sessions tab.' })
    } catch (e) { setMessage({ error: true, text: e.message }) }
    load()
  }

  // Group by the date in the VIEWER'S zone, which may differ from the tutor's date.
  const days = Object.groupBy(slots ?? [], (s) => dayLabel(s.startUtc, zone))

  return (
    <section>
      <div className="bar">
        <label>Subject
          <select value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
            <option value="">Any</option>
            {data.subjects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
          </select>
        </label>
        <label>Tutor
          <select value={tutor?.id ?? ''} onChange={(e) => setTutorId(e.target.value)}>
            {tutors.map((t) => (
              <option key={t.id} value={t.id}>
                {t.name} ({t.ratingCount ? `★ ${t.averageRating}, ${t.ratingCount}` : 'no ratings'})
              </option>
            ))}
          </select>
        </label>
        <label>Length
          <select value={duration} onChange={(e) => setDuration(Number(e.target.value))}>
            {[30, 60, 90].map((m) => <option key={m} value={m}>{m} min</option>)}
          </select>
        </label>
      </div>

      {!tutor && <p>No tutor teaches this subject yet.</p>}
      {tutor && <p className="muted">{tutor.name} is in {tutor.timeZoneId}. Teaching: {subject?.name}.</p>}
      {message && <p className={message.error ? 'error' : 'ok'}>{message.text}</p>}

      <div className="bar">
        <button disabled={week === 0} onClick={() => setWeek(week - 1)}>← Previous 7 days</button>
        <button disabled={week === 12} onClick={() => setWeek(week + 1)}>Next 7 days →</button>
      </div>

      {slots === null && <p>Loading…</p>}
      {slots?.length === 0 && tutor && <p>No free times in these 7 days.</p>}
      {Object.entries(days).map(([day, list]) => (
        <div className="card" key={day}>
          <h3>{day}</h3>
          <div className="slots">
            {list.map((slot) => (
              <button key={slot.startUtc} onClick={() => book(slot)}
                title={`Tutor's time: ${fullLabel(slot.startUtc, tutor.timeZoneId)}`}>
                <strong>{timeLabel(slot.startUtc, zone)}</strong>
                <small>tutor {timeLabel(slot.startUtc, tutor.timeZoneId)}</small>
              </button>
            ))}
          </div>
        </div>
      ))}
    </section>
  )
}
