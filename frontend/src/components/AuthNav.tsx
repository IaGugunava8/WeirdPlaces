import { Link, useNavigate } from 'react-router-dom'
import { LogOut, Plus, User as UserIcon } from 'lucide-react'
import { useAuth } from '../auth'

/** Sign-in link, or the signed-in user's name with the actions their role allows. */
export function AuthNav({ city }: { city: string }) {
  const { user, loading, logout } = useAuth()
  const navigate = useNavigate()
  if (loading) return null

  if (!user) return <span className="auth-nav"><Link className="auth-link" to="/login">Sign in</Link><Link className="auth-link auth-link-solid" to="/register">Join</Link></span>

  return <span className="auth-nav">
    {user.role === 'Admin' && <Link className="auth-link auth-link-solid" to={`/${city}/admin/places/new`}><Plus size={13} /> Add place</Link>}
    <span className="auth-user" title={user.email}><UserIcon size={13} /> {user.displayName}{user.role === 'Admin' && <b className="role-badge">admin</b>}</span>
    <button className="auth-link" onClick={() => { logout(); navigate(`/${city}`) }}><LogOut size={13} /> Sign out</button>
  </span>
}
