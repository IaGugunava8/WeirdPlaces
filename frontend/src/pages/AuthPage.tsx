import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api'
import { useAuth } from '../auth'

/** Sign-in and registration share one page: /login and /register. */
export function AuthPage({ mode, home }: { mode: 'login' | 'register'; home: string }) {
  const { user, login, register } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? home
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)
  const isRegister = mode === 'register'

  if (user) return <Navigate to={from} replace />

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true); setErrors({}); setMessage('')
    try {
      if (isRegister) await register(email, password, displayName)
      else await login(email, password)
      navigate(from, { replace: true })
    } catch (e) {
      const error = e as ApiError
      if (error.status === 401) setMessage('Email or password is incorrect.')
      else if (error.status === 429) setMessage('Too many attempts. Wait a minute and try again.')
      else { setErrors(error.fields ?? {}); setMessage(Object.keys(error.fields ?? {}).length ? '' : error.message) }
    } finally { setBusy(false) }
  }

  const field = (name: string) => errors[name]?.[0] && <small className="field-error">{errors[name][0]}</small>

  return <section className="page-section auth-page">
    <p className="eyebrow">{isRegister ? 'JOIN THE FIELD GUIDE' : 'WELCOME BACK'}</p>
    <h1>{isRegister ? <>Make an <em>account.</em></> : <>Sign <em>in.</em></>}</h1>
    <form className="form-card" onSubmit={submit} noValidate>
      {isRegister && <label>Display name<input value={displayName} onChange={e => setDisplayName(e.target.value)} maxLength={100} autoComplete="nickname" required />{field('displayName')}</label>}
      <label>Email<input type="email" value={email} onChange={e => setEmail(e.target.value)} autoComplete="email" required />{field('email')}</label>
      <label>Password<input type="password" value={password} onChange={e => setPassword(e.target.value)} minLength={isRegister ? 8 : undefined} autoComplete={isRegister ? 'new-password' : 'current-password'} required />{field('password')}</label>
      {isRegister && <p className="form-hint">At least 8 characters.</p>}
      {message && <div className="error-message" role="alert">{message}</div>}
      <button className="button button-dark" disabled={busy}>{busy ? 'One moment…' : isRegister ? 'Create account' : 'Sign in'}</button>
      <p className="form-hint">{isRegister
        ? <>Already have an account? <Link to="/login" state={location.state}>Sign in</Link></>
        : <>New here? <Link to="/register" state={location.state}>Create an account</Link></>}</p>
    </form>
  </section>
}
