async function request(path, method = 'GET', body) {
  const res = await fetch('/api' + path, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : undefined,
    body: body ? JSON.stringify(body) : undefined,
  })
  const text = await res.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { /* not JSON */ }
  if (!res.ok) throw new Error(data?.error ?? `Request failed (${res.status}). Is the API running?`)
  return data
}

export const api = {
  get: (path) => request(path),
  post: (path, body) => request(path, 'POST', body),
  del: (path) => request(path, 'DELETE'),
}
