import { useState } from 'react'
import { api } from '../api.js'
import { browserZone } from '../time.js'
import ZoneSelect from '../ZoneSelect.jsx'

const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday']

export default function Manage({ data, reload }) {
  const [error, setError] = useState('')

  // Returns true on success so a form knows it can clear itself.
  async function run(action) {
    setError('')
    try { await action(); await reload(); return true }
    catch (e) { setError(e.message); return false }
  }

  return (
    <section>
      {error && <p className="error">{error}</p>}
      <SubjectForm subjects={data.subjects} run={run} />
      <PersonForm title="Add student" run={run} onSave={(p) => api.post('/students', p)} />
      <PersonForm title="Add tutor" run={run} subjects={data.subjects} onSave={(p) => api.post('/tutors', p)} />
      <Availability tutors={data.tutors} run={run} />
    </section>
  )
}

function SubjectForm({ subjects, run }) {
  const [name, setName] = useState('')
  async function submit(e) {
    e.preventDefault()
    if (await run(() => api.post('/subjects', { name }))) setName('')
  }
  return (
    <form className="card" onSubmit={submit}>
      <h3>Subjects</h3>
      <p className="muted">{subjects.map((s) => s.name).join(', ')}</p>
      <div className="bar">
        <input required placeholder="New subject" value={name} onChange={(e) => setName(e.target.value)} />
        <button>Add</button>
      </div>
    </form>
  )
}

function PersonForm({ title, subjects, onSave, run }) {
  const empty = { name: '', email: '', timeZoneId: browserZone, subjectIds: [] }
  const [form, setForm] = useState(empty)
  const set = (key, value) => setForm((f) => ({ ...f, [key]: value }))

  async function submit(e) {
    e.preventDefault()
    if (await run(() => onSave(form))) setForm(empty)
  }

  return (
    <form className="card" onSubmit={submit}>
      <h3>{title}</h3>
      <div className="bar">
        <input required placeholder="Name" value={form.name} onChange={(e) => set('name', e.target.value)} />
        <input required type="email" placeholder="Email" value={form.email} onChange={(e) => set('email', e.target.value)} />
        <ZoneSelect value={form.timeZoneId} onChange={(z) => set('timeZoneId', z)} />
      </div>
      {subjects && (
        <div className="bar">
          {subjects.map((s) => (
            <label key={s.id} className="check">
              <input type="checkbox" checked={form.subjectIds.includes(s.id)}
                onChange={(e) => set('subjectIds', e.target.checked
                  ? [...form.subjectIds, s.id]
                  : form.subjectIds.filter((id) => id !== s.id))} />
              {s.name}
            </label>
          ))}
        </div>
      )}
      <button>Add</button>
    </form>
  )
}

function Availability({ tutors, run }) {
  const [tutorId, setTutorId] = useState('')
  const [day, setDay] = useState(1)
  const [start, setStart] = useState('09:00')
  const [end, setEnd] = useState('12:00')
  const tutor = tutors.find((t) => t.id === Number(tutorId)) ?? tutors[0]
  if (!tutor) return null

  function submit(e) {
    e.preventDefault()
    run(() => api.post(`/tutors/${tutor.id}/availability`, { day, start, end }))
  }

  return (
    <div className="card">
      <h3>Tutor weekly availability</h3>
      <div className="bar">
        <select value={tutor.id} onChange={(e) => setTutorId(e.target.value)}>
          {tutors.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
        </select>
        <span className="muted">Times are in {tutor.timeZoneId}</span>
      </div>
      <ul>
        {tutor.availability.map((a) => (
          <li key={a.id}>
            {dayNames[a.day]} {a.start.slice(0, 5)}–{a.end.slice(0, 5)}{' '}
            <button onClick={() => run(() => api.del(`/tutors/${tutor.id}/availability/${a.id}`))}>Remove</button>
          </li>
        ))}
      </ul>
      <form className="bar" onSubmit={submit}>
        <select value={day} onChange={(e) => setDay(Number(e.target.value))}>
          {dayNames.map((name, i) => <option key={name} value={i}>{name}</option>)}
        </select>
        <input type="time" required value={start} onChange={(e) => setStart(e.target.value)} />
        <input type="time" required value={end} onChange={(e) => setEnd(e.target.value)} />
        <button>Add window</button>
      </form>
    </div>
  )
}
