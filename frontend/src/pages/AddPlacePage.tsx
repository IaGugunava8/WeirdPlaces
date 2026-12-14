import { useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { Link, Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import { ApiError, api, type NewPlace } from '../api'
import { useAuth } from '../auth'
import { useQuery } from '../hooks/useQuery'

const num = (value: string) => (value.trim() === '' ? undefined : Number(value))
const text = (value: string) => value.trim() || undefined

// Defined at module level on purpose: a component created inside the page would be a new type on
// every render, remounting its inputs and dropping focus after each keystroke.
function Field({ name, label, errors, children }: { name: string; label: string; errors: Record<string, string[]>; children: ReactNode }) {
  return <label>{label}{children}{errors[name]?.[0] && <small className="field-error">{errors[name][0]}</small>}</label>
}

/** Admin-only form for adding a place. The server enforces the same rule; this page just saves a round trip. */
export function AddPlacePage() {
  const { city = '' } = useParams()
  const { user, loading: authLoading } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()
  const { data: taxonomy } = useQuery(api.taxonomy, [])
  const { data: cityInfo } = useQuery(() => api.city(city), [city])

  const [form, setForm] = useState({
    name: '', slug: '', localName: '', tagline: '', description: '', whyItsWeird: '', howToFind: '', insiderTip: '',
    category: '', neighborhood: '', weirdnessLevel: '3', priceLevel: '', typicalVisitMinutes: '',
    latitude: '', longitude: '', address: '', localAddress: '', website: '', instagramHandle: '', phone: '', hoursNote: '',
    isHiddenGem: false, isSurpriseEligible: true, isCult: false, publish: true,
  })
  const [moods, setMoods] = useState<Record<string, number>>({})
  const [tags, setTags] = useState<string[]>([])
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [message, setMessage] = useState('')
  const [created, setCreated] = useState<{ slug: string; status: string } | null>(null)
  const [busy, setBusy] = useState(false)

  if (authLoading) return <div className="loading-state"><div className="loader" /></div>
  if (!user) return <Navigate to="/login" state={{ from: location.pathname }} replace />
  if (user.role !== 'Admin') return <section className="page-section"><h1>Admins <em>only.</em></h1><p className="hero-intro">Your account can browse places, but adding them needs an admin.</p><Link className="button button-light" to={`/${city}`}>Back to discovering</Link></section>

  const set = <K extends keyof typeof form>(key: K, value: (typeof form)[K]) => setForm(f => ({ ...f, [key]: value }))
  const categories = taxonomy?.categories.flatMap(group => [{ slug: group.slug, name: group.name, parent: true }, ...group.children.map(c => ({ slug: c.slug, name: c.name, parent: false }))]) ?? []

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true); setErrors({}); setMessage('')

    const latitude = num(form.latitude), longitude = num(form.longitude)
    const local: Record<string, string[]> = {}
    if (!form.name.trim()) local.name = ['Name is required.']
    if (!form.category) local.category = ['Choose a category.']
    if (latitude === undefined || Number.isNaN(latitude)) local.latitude = ['Enter a latitude, like 41.6934.']
    if (longitude === undefined || Number.isNaN(longitude)) local.longitude = ['Enter a longitude, like 44.8015.']
    if (Object.keys(local).length) { setErrors(local); setMessage('Please fix the highlighted fields.'); setBusy(false); return }

    const place: NewPlace = {
      name: form.name.trim(), slug: text(form.slug), localName: text(form.localName), tagline: text(form.tagline),
      description: text(form.description), whyItsWeird: text(form.whyItsWeird), howToFind: text(form.howToFind), insiderTip: text(form.insiderTip),
      category: form.category, neighborhood: text(form.neighborhood), weirdnessLevel: Number(form.weirdnessLevel),
      priceLevel: num(form.priceLevel), isHiddenGem: form.isHiddenGem, isSurpriseEligible: form.isSurpriseEligible,
      isCult: form.isCult, typicalVisitMinutes: num(form.typicalVisitMinutes), latitude: latitude!, longitude: longitude!,
      address: text(form.address), localAddress: text(form.localAddress), website: text(form.website),
      instagramHandle: text(form.instagramHandle), phone: text(form.phone), hoursNote: text(form.hoursNote),
      moods: Object.entries(moods).map(([slug, intensity]) => ({ slug, intensity })), tags, publish: form.publish,
    }

    try {
      const result = await api.createPlace(city, place)
      if (result.status === 'Published') navigate(`/${city}/places/${result.slug}`)
      else setCreated({ slug: result.slug, status: result.status })
    } catch (e) {
      const error = e as ApiError
      setErrors(error.fields ?? {})
      setMessage(error.status === 401 || error.status === 403 ? 'Your session no longer has permission to add places. Sign in again.' : Object.keys(error.fields ?? {}).length ? 'Please fix the highlighted fields.' : error.message)
    } finally { setBusy(false) }
  }

  if (created) return <section className="page-section"><p className="eyebrow">SAVED</p><h1>Saved as <em>{created.status.toLowerCase()}.</em></h1><p className="hero-intro">“{created.slug}” was created but is not public yet.</p><button className="button button-dark" onClick={() => { setCreated(null); setForm(f => ({ ...f, name: '', slug: '' })) }}>Add another</button></section>

  const err = (name: string) => errors[name]?.[0] && <small className="field-error">{errors[name][0]}</small>
  const input = (name: keyof typeof form, props: React.InputHTMLAttributes<HTMLInputElement> = {}) =>
    <input value={form[name] as string} onChange={e => set(name, e.target.value as never)} {...props} />
  const area = (name: keyof typeof form, rows = 3) => <textarea rows={rows} value={form[name] as string} onChange={e => set(name, e.target.value as never)} />

  return <section className="page-section">
    <p className="eyebrow">ADMIN</p>
    <h1>Add a <em>place.</em></h1>
    <p className="hero-intro">New places in {cityInfo?.name ?? city}. Published places appear immediately.</p>
    <form className="form-card form-wide" onSubmit={submit} noValidate>
      <fieldset><legend>The basics</legend>
        <Field errors={errors} name="name" label="Name *">{input('name', { maxLength: 200 })}</Field>
        <Field errors={errors} name="slug" label="URL slug (optional, made from the name)">{input('slug', { maxLength: 128, placeholder: 'cafe-gabriadze' })}</Field>
        <Field errors={errors} name="localName" label="Name as written on the sign">{input('localName', { maxLength: 200 })}</Field>
        <Field errors={errors} name="tagline" label="Tagline">{input('tagline', { maxLength: 200 })}</Field>
        <div className="form-row">
          <Field errors={errors} name="category" label="Category *"><select value={form.category} onChange={e => set('category', e.target.value)}><option value="">Choose…</option>{categories.map(c => <option key={c.slug} value={c.slug}>{c.parent ? c.name : `— ${c.name}`}</option>)}</select></Field>
          <Field errors={errors} name="neighborhood" label="Neighborhood"><select value={form.neighborhood} onChange={e => set('neighborhood', e.target.value)}><option value="">None</option>{cityInfo?.neighborhoods.map(n => <option key={n.slug} value={n.slug}>{n.name}</option>)}</select></Field>
        </div>
      </fieldset>

      <fieldset><legend>The editorial voice</legend>
        <Field errors={errors} name="whyItsWeird" label="Why it's weird">{area('whyItsWeird')}</Field>
        <Field errors={errors} name="howToFind" label="How to find it">{area('howToFind')}</Field>
        <Field errors={errors} name="insiderTip" label="Insider tip">{area('insiderTip')}</Field>
        <Field errors={errors} name="description" label="Write-up (Markdown)">{area('description', 6)}</Field>
      </fieldset>

      <fieldset><legend>Where</legend>
        <div className="form-row">
          <Field errors={errors} name="latitude" label="Latitude *">{input('latitude', { inputMode: 'decimal', placeholder: '41.6934' })}</Field>
          <Field errors={errors} name="longitude" label="Longitude *">{input('longitude', { inputMode: 'decimal', placeholder: '44.8015' })}</Field>
        </div>
        <Field errors={errors} name="address" label="Address">{input('address', { maxLength: 300 })}</Field>
        <Field errors={errors} name="localAddress" label="Address to show a taxi driver">{input('localAddress', { maxLength: 300 })}</Field>
      </fieldset>

      <fieldset><legend>Feel</legend>
        <div className="form-row">
          <Field errors={errors} name="weirdnessLevel" label="Weirdness (1 quirky – 5 truly strange)"><select value={form.weirdnessLevel} onChange={e => set('weirdnessLevel', e.target.value)}>{[1, 2, 3, 4, 5].map(n => <option key={n}>{n}</option>)}</select></Field>
          <Field errors={errors} name="priceLevel" label="Price"><select value={form.priceLevel} onChange={e => set('priceLevel', e.target.value)}><option value="">n/a</option><option value="0">Free</option><option value="1">$</option><option value="2">$$</option><option value="3">$$$</option><option value="4">$$$$</option></select></Field>
          <Field errors={errors} name="typicalVisitMinutes" label="Typical visit (minutes)">{input('typicalVisitMinutes', { type: 'number', min: 1 })}</Field>
        </div>
        <div className="chip-group" role="group" aria-label="Moods">
          <span className="chip-label">Moods</span>
          {taxonomy?.moods.map(m => {
            const on = m.slug in moods
            return <span key={m.slug} className={`chip ${on ? 'on' : ''}`}>
              <button type="button" onClick={() => setMoods(({ [m.slug]: _, ...rest }) => on ? rest : { ...rest, [m.slug]: 3 })} aria-pressed={on}>{m.name}</button>
              {on && <select aria-label={`${m.name} intensity`} value={moods[m.slug]} onChange={e => setMoods(cur => ({ ...cur, [m.slug]: Number(e.target.value) }))}>{[1, 2, 3, 4, 5].map(n => <option key={n}>{n}</option>)}</select>}
            </span>
          })}
          {err('moods')}
        </div>
        <div className="chip-group" role="group" aria-label="Tags">
          <span className="chip-label">Tags</span>
          {taxonomy?.tags.map(t => <span key={t.slug} className={`chip ${tags.includes(t.slug) ? 'on' : ''}`}><button type="button" aria-pressed={tags.includes(t.slug)} onClick={() => setTags(cur => cur.includes(t.slug) ? cur.filter(x => x !== t.slug) : [...cur, t.slug])}>{t.name}</button></span>)}
        </div>
      </fieldset>

      <fieldset><legend>Practical</legend>
        <Field errors={errors} name="hoursNote" label="Hours note">{input('hoursNote', { maxLength: 300, placeholder: 'whenever the owner wakes up' })}</Field>
        <div className="form-row">
          <Field errors={errors} name="website" label="Website">{input('website', { type: 'url', placeholder: 'https://' })}</Field>
          <Field errors={errors} name="instagramHandle" label="Instagram">{input('instagramHandle', { maxLength: 100 })}</Field>
          <Field errors={errors} name="phone" label="Phone">{input('phone', { maxLength: 32 })}</Field>
        </div>
      </fieldset>

      <fieldset><legend>Publishing</legend>
        <label className="check"><input type="checkbox" checked={form.isHiddenGem} onChange={e => set('isHiddenGem', e.target.checked)} /> Hidden gem</label>
        <label className="check"><input type="checkbox" checked={form.isCult} onChange={e => set('isCult', e.target.checked)} /> Cult place</label>
        <label className="check"><input type="checkbox" checked={form.isSurpriseEligible} onChange={e => set('isSurpriseEligible', e.target.checked)} /> Can appear in Surprise Me</label>
        <label className="check"><input type="checkbox" checked={form.publish} onChange={e => set('publish', e.target.checked)} /> Publish now (untick to save as a draft)</label>
      </fieldset>

      {message && <div className="error-message" role="alert">{message}</div>}
      <button className="button button-dark" disabled={busy}>{busy ? 'Saving…' : form.publish ? 'Publish place' : 'Save draft'}</button>
    </form>
  </section>
}
