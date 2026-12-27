import { useCallback, useEffect, useState } from 'react'
import { api } from './api.js'
import ZoneSelect from './ZoneSelect.jsx'
import Book from './pages/Book.jsx'
import Sessions from './pages/Sessions.jsx'
import Manage from './pages/Manage.jsx'

const tabs = ['Book', 'Sessions', 'Manage']

export default function App() {
  const [tab, setTab] = useState('Book')
  const [data, setData] = useState({ tutors: [], students: [], subjects: [] })
  const [studentId, setStudentId] = useState(null)
  const [zone, setZone] = useState(null)
  const [error, setError] = useState('')

  const reload = useCallback(async () => {
    try {
      const [tutors, students, subjects] = await Promise.all(
        ['/tutors', '/students', '/subjects'].map(api.get))
      setData({ tutors, students, subjects })
      setError('')
    } catch (e) { setError(e.message) }
  }, [])

  useEffect(() => { reload() }, [reload])

  // There is no login: pick which student you are.
  const student = data.students.find((s) => s.id === studentId) ?? data.students[0]
  const viewZone = zone ?? student?.timeZoneId ?? 'UTC'

  return (
    <main>
      <header>
        <h1>Tutoring Platform</h1>
        <nav>
          {tabs.map((t) => (
            <button key={t} className={t === tab ? 'active' : ''} onClick={() => setTab(t)}>{t}</button>
          ))}
        </nav>
      </header>

      {error && <p className="error">{error} <button onClick={reload}>Retry</button></p>}

      {student && (
        <div className="bar">
          <label>Student
            <select value={student.id} onChange={(e) => { setStudentId(Number(e.target.value)); setZone(null) }}>
              {data.students.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
            </select>
          </label>
          <label>Show times in <ZoneSelect value={viewZone} onChange={setZone} /></label>
        </div>
      )}

      {tab === 'Book' && student && <Book data={data} student={student} zone={viewZone} />}
      {tab === 'Sessions' && student && <Sessions student={student} zone={viewZone} onRated={reload} />}
      {tab === 'Manage' && <Manage data={data} reload={reload} />}
    </main>
  )
}
