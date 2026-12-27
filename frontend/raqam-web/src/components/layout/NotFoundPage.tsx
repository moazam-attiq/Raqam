import { ArrowRight, House, LayoutDashboard } from 'lucide-react'
import { Link } from 'react-router'
import { ThemeToggle } from '@/components/theme/ThemeToggle'
import { Wordmark } from './Wordmark'

/** Unknown front-end URLs never need a session check or the private application shell. */
export function NotFoundPage() {
  return (
    <div className="flex min-h-screen flex-col bg-canvas">
      <header className="bg-side px-5 py-4 sm:px-8">
        <div className="mx-auto flex max-w-7xl items-center justify-between gap-4">
          <Link to="/" aria-label="Raqam home"><Wordmark /></Link>
          <ThemeToggle variant="side" />
        </div>
      </header>
      <main className="grid flex-1 place-items-center px-5 py-16 text-center" id="main">
        <div className="max-w-lg">
          <p className="text-7xl font-semibold tracking-[-0.06em] text-brand sm:text-9xl" aria-hidden="true">404</p>
          <h1 className="mt-4 text-3xl font-semibold tracking-tight sm:text-4xl">Page not found</h1>
          <p className="mt-3 leading-relaxed text-muted">That address doesn't exist or may have changed. You can return to the homepage or open your dashboard.</p>
          <div className="mt-8 flex flex-wrap justify-center gap-3">
            <Link to="/" className="inline-flex min-h-12 items-center justify-center gap-2 rounded-lg bg-brand px-5 py-3 text-sm font-semibold text-on-brand hover:bg-brand-hover"><House className="size-4" aria-hidden="true" /> Back to home</Link>
            <Link to="/dashboard" className="inline-flex min-h-12 items-center justify-center gap-2 rounded-lg border border-line bg-surface px-5 py-3 text-sm font-semibold text-fg hover:bg-sunken"><LayoutDashboard className="size-4" aria-hidden="true" /> Go to dashboard <ArrowRight className="size-4" aria-hidden="true" /></Link>
          </div>
        </div>
      </main>
    </div>
  )
}
