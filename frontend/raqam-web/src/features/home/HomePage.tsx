import {
  ArrowDownLeft,
  ArrowLeftRight,
  ArrowRight,
  ArrowUpRight,
  Bell,
  BriefcaseBusiness,
  Camera,
  ChartColumn,
  Check,
  Code2,
  FileUp,
  Globe,
  HandCoins,
  LayoutDashboard,
  LockKeyhole,
  Mail,
  MessageCircle,
  PiggyBank,
  Repeat,
  ShieldCheck,
  Target,
  Users,
  Wallet,
} from "lucide-react";
import { Link } from "react-router";
import { ThemeToggle } from "@/components/theme/ThemeToggle";
import { Wordmark } from "@/components/layout/Wordmark";
import { creator } from "./creator-links";

const features = [
  {
    icon: Wallet,
    title: "Accounts & transactions",
    description:
      "Track cash, bank accounts and digital wallets. Record income, expenses and transfers in a single, organized ledger.",
  },
  {
    icon: PiggyBank,
    title: "Budgets & categories",
    description:
      "Create your own categories, set monthly spending limits and see how much of each budget you have used.",
  },
  {
    icon: Repeat,
    title: "Recurring transactions",
    description:
      "Schedule routine income and expenses daily, weekly or monthly, and manage upcoming or paused schedules.",
  },
  {
    icon: Target,
    title: "Savings goals",
    description:
      "Set targets, record contributions and monitor progress without counting virtual savings as spending.",
  },
  {
    icon: HandCoins,
    title: "Money lent & borrowed",
    description:
      "Keep track of what you owe, what others owe you, repayments and outstanding due dates.",
  },
  {
    icon: FileUp,
    title: "Statement imports",
    description:
      "Import CSV statements, map columns, review transactions and avoid duplicate imports before confirming.",
  },
  {
    icon: ChartColumn,
    title: "Insights & reports",
    description:
      "Compare income and expenses, explore account and category breakdowns, and download CSV, Excel or PDF reports.",
  },
  {
    icon: Bell,
    title: "Notifications",
    description:
      "Review budget alerts, recurring reminders and debt due dates. Opt in to browser push where supported and configured.",
  },
  {
    icon: ShieldCheck,
    title: "Private by design",
    description:
      "Authenticated access, owner-scoped financial records, secure sessions and optional authenticator-based two-step verification.",
  },
];

const steps = [
  {
    title: "Set up your accounts",
    description:
      "Add the places you keep money, starting with their opening balances.",
  },
  {
    title: "Record what moves",
    description:
      "Log income, spending and transfers, or review a CSV import. Categorize entries as you go.",
  },
  {
    title: "Plan with your own numbers",
    description:
      "Review your dashboard, set budgets and savings goals, and make informed decisions.",
  },
];

const actionClass =
  "inline-flex min-h-12 items-center justify-center gap-2 rounded-lg bg-brand px-5 py-3 text-sm font-semibold text-on-brand transition-colors hover:bg-brand-hover";
const secondaryClass =
  "inline-flex min-h-12 items-center justify-center gap-2 rounded-lg border border-line bg-surface px-5 py-3 text-sm font-semibold text-fg transition-colors hover:bg-sunken";

/** An explicitly illustrative ledger, independent of any account, session or API. */
function LedgerPreview() {
  return (
    <figure className="relative mx-auto w-full max-w-lg self-center">
      <div className="rounded-[1.25rem] border border-side-line bg-side p-5 text-side-fg shadow-xl sm:p-7">
        <div className="flex items-center justify-between gap-4 border-b border-side-line pb-4">
          <Wordmark />
          <span className="text-xs font-medium text-side-muted">
            Example overview
          </span>
        </div>
        <div className="pt-6 pb-5">
          <p className="text-sm text-side-muted">Total balance</p>
          <p className="mt-1 flex flex-wrap items-baseline gap-2 text-4xl font-semibold tracking-tight tabular-nums sm:text-5xl">
            <span className="text-lg font-medium text-gold">PKR</span> 125,000
          </p>
        </div>
        <div className="grid grid-cols-2 gap-3">
          <div className="rounded-xl border border-side-line bg-side-hover p-3 sm:p-4">
            <p className="flex items-center gap-1.5 text-xs text-side-muted">
              <ArrowDownLeft
                aria-hidden="true"
                className="size-4 text-emerald-300"
              />{" "}
              Income
            </p>
            <p className="mt-2 text-lg font-semibold tabular-nums sm:text-xl">
              80,000
            </p>
          </div>
          <div className="rounded-xl border border-side-line bg-side-hover p-3 sm:p-4">
            <p className="flex items-center gap-1.5 text-xs text-side-muted">
              <ArrowUpRight
                aria-hidden="true"
                className="size-4 text-orange-300"
              />{" "}
              Expenses
            </p>
            <p className="mt-2 text-lg font-semibold tabular-nums sm:text-xl">
              35,000
            </p>
          </div>
        </div>
        <div className="mt-4 rounded-xl bg-surface p-4 text-fg sm:p-5">
          <div className="flex items-center justify-between gap-2">
            <span className="text-sm font-semibold">Monthly budget</span>
            <span className="text-sm font-medium text-brand tabular-nums">
              70%
            </span>
          </div>
          <div
            className="mt-3 h-2 overflow-hidden rounded-full bg-sunken"
            role="progressbar"
            aria-label="Illustrative budget used"
            aria-valuenow={70}
            aria-valuemin={0}
            aria-valuemax={100}
          >
            <div className="h-full w-[70%] rounded-full bg-brand" />
          </div>
          <p className="mt-2 text-xs text-muted">PKR 35,000 of 50,000 spent</p>
          <div className="mt-4 flex items-center justify-between gap-2 border-t border-line pt-4">
            <span className="flex items-center gap-2 text-sm font-medium">
              <Target className="size-4 text-brand" aria-hidden="true" />{" "}
              Emergency fund
            </span>
            <span className="text-sm font-medium tabular-nums">PKR 45,000</span>
          </div>
        </div>
      </div>
      <figcaption className="mt-3 text-center text-xs text-muted">
        Illustrative figures only — no real account data.
      </figcaption>
    </figure>
  );
}

function CreatorLinks() {
  const contacts = [
    { label: "GitHub", href: creator.github, icon: Code2 },
    { label: "LinkedIn", href: creator.linkedin, icon: BriefcaseBusiness },
    { label: "Instagram", href: creator.instagram, icon: Camera },
    { label: "Facebook", href: creator.facebook, icon: Users },
    { label: "WhatsApp", href: creator.whatsapp, icon: MessageCircle },
    {
      label: "Email",
      href: creator.email ? `mailto:${creator.email}` : "",
      icon: Mail,
    },
    { label: "Portfolio", href: creator.website, icon: Globe },
  ].filter((contact) => contact.href);

  return (
    <ul
      className="mt-5 flex flex-wrap gap-2"
      aria-label="Creator contact links"
    >
      {contacts.map(({ label, href, icon: Icon }) => (
        <li key={label}>
          <a
            className="inline-flex min-h-11 items-center gap-2 rounded-lg border border-line bg-surface px-3 py-2 text-sm font-medium text-fg hover:border-brand hover:text-brand"
            href={href}
            {...(href.startsWith("mailto:")
              ? {}
              : { target: "_blank", rel: "noopener noreferrer" })}
          >
            <Icon className="size-4" aria-hidden="true" />
            {label}
            {!href.startsWith("mailto:") && (
              <ArrowUpRight className="size-3" aria-hidden="true" />
            )}
          </a>
        </li>
      ))}
    </ul>
  );
}

/** The public project introduction is static content: no auth, financial queries or analytics. */
export function HomePage() {
  return (
    <div className="min-h-screen bg-canvas">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:fixed focus:left-2 focus:top-2 focus:z-50 focus:rounded-md focus:bg-surface focus:px-3 focus:py-2 focus:text-fg"
      >
        Skip to content
      </a>
      <header className="sticky top-0 z-40 border-b border-side-line bg-side text-side-fg">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-x-6 gap-y-3 px-5 py-4 sm:px-8 lg:px-12">
          <Link to="/" aria-label="Raqam home">
            <Wordmark />
          </Link>
          <nav
            aria-label="Public navigation"
            className="order-3 flex w-full flex-wrap items-center gap-x-6 gap-y-2 text-sm font-medium text-side-muted md:order-none md:w-auto"
          >
            <a href="#features" className="hover:text-side-fg">
              Features
            </a>
            <a href="#how-it-works" className="hover:text-side-fg">
              How it works
            </a>
            <a href="#about" className="hover:text-side-fg">
              About
            </a>
          </nav>
          <div className="flex items-center gap-3">
            <ThemeToggle variant="side" />
            <Link
              to="/sign-in"
              className="rounded-lg bg-gold px-4 py-2 text-sm font-semibold text-[#141a38] transition-colors hover:bg-[#ffc65b]"
            >
              Sign in
            </Link>
          </div>
        </div>
      </header>

      <main id="main" tabIndex={-1} className="scroll-mt-32 md:scroll-mt-20">
        <div className="border-b border-line bg-surface">
          <section className="mx-auto grid max-w-7xl items-center gap-10 px-5 py-14 sm:px-8 sm:py-20 lg:grid-cols-[1.1fr_0.9fr] lg:gap-16 lg:px-12 lg:py-24">
            <div>
              <p className="mb-5 flex items-center gap-3 text-sm font-medium text-brand">
                <span className="h-px w-8 bg-gold" /> Personal finance, built
                for PKR
              </p>
              <h1 className="max-w-2xl text-[clamp(2.75rem,6vw,5rem)] font-semibold leading-[1.03] tracking-[-0.045em] text-fg">
                Know where
                <br className="hidden sm:block" /> your money goes
                <span className="text-brand">.</span>
              </h1>
              <p className="mt-6 max-w-xl text-lg leading-relaxed text-muted">
                Raqam brings your accounts, spending, savings and financial
                commitments together in one private personal ledger — so every
                rupee has a place.
              </p>
              <div className="mt-8 flex flex-wrap gap-3">
                <Link to="/dashboard" className={actionClass}>
                  Open dashboard{" "}
                  <ArrowRight className="size-4" aria-hidden="true" />
                </Link>
                <a href="#features" className={secondaryClass}>
                  Explore features
                </a>
              </div>
              <p className="mt-7 text-sm leading-relaxed text-muted">
                <LockKeyhole
                  className="mr-1 inline size-4 text-brand"
                  aria-hidden="true"
                />{" "}
                Private, single-owner workspace. No public registration.
              </p>
            </div>
            <LedgerPreview />
          </section>
        </div>

        <section
          id="features"
          className="mx-auto max-w-7xl scroll-mt-32 md:scroll-mt-20 px-5 py-16 sm:px-8 sm:py-20 lg:px-12"
          aria-labelledby="features-title"
        >
          <div className="mb-9 max-w-2xl">
            <h2
              id="features-title"
              className="text-3xl font-semibold tracking-tight sm:text-4xl"
            >
              Everything you need to manage your money.
            </h2>
            <p className="mt-3 text-base leading-relaxed text-muted">
              From everyday purchases to long-term plans, each part of Raqam is
              connected to the same ledger.
            </p>
          </div>
          <div className="grid overflow-hidden rounded-xl border border-line bg-line gap-px sm:grid-cols-2 lg:grid-cols-3">
            {features.map(({ icon: Icon, title, description }) => (
              <article key={title} className="bg-surface px-6 py-7 sm:p-7">
                <Icon
                  className="mb-5 size-6 text-brand"
                  strokeWidth={1.8}
                  aria-hidden="true"
                />
                <h3 className="text-lg font-semibold tracking-tight">
                  {title}
                </h3>
                <p className="mt-2 text-sm leading-relaxed text-muted">
                  {description}
                </p>
              </article>
            ))}
          </div>
        </section>

        <section
          id="how-it-works"
          className="scroll-mt-32 md:scroll-mt-20 border-y border-line bg-surface"
          aria-labelledby="workflow-title"
        >
          <div className="mx-auto grid max-w-7xl gap-10 px-5 py-16 sm:px-8 sm:py-20 lg:grid-cols-[0.8fr_1.2fr] lg:px-12">
            <div>
              <h2
                id="workflow-title"
                className="text-3xl font-semibold tracking-tight sm:text-4xl"
              >
                Start with a clear picture.
              </h2>
              <p className="mt-4 max-w-md leading-relaxed text-muted">
                Raqam is made for the everyday habit of recording and reviewing
                your own money. There is no automatic bank connection to set up.
              </p>
              <Link
                to="/dashboard"
                className="mt-6 inline-flex items-center gap-2 font-semibold text-brand hover:underline"
              >
                Go to your ledger{" "}
                <ArrowRight className="size-4" aria-hidden="true" />
              </Link>
            </div>
            <ol className="divide-y divide-line border-y border-line">
              {steps.map((step, index) => (
                <li key={step.title} className="flex gap-5 py-5">
                  <span className="flex size-9 shrink-0 items-center justify-center rounded-full bg-brand-soft text-sm font-semibold text-brand-soft-fg">
                    {index + 1}
                  </span>
                  <div>
                    <h3 className="text-lg font-semibold">{step.title}</h3>
                    <p className="mt-1 text-sm leading-relaxed text-muted">
                      {step.description}
                    </p>
                  </div>
                </li>
              ))}
            </ol>
          </div>
        </section>

        <section
          aria-labelledby="trust-title"
          className="mx-auto max-w-7xl px-5 py-16 sm:px-8 sm:py-20 lg:px-12"
        >
          <div className="grid gap-8 rounded-2xl bg-side p-7 text-side-fg sm:p-10 lg:grid-cols-2 lg:gap-12">
            <div>
              <ShieldCheck
                className="mb-5 size-8 text-gold"
                aria-hidden="true"
              />
              <h2
                id="trust-title"
                className="text-3xl font-semibold tracking-tight sm:text-4xl"
              >
                Good insights start with accurate records.
              </h2>
              <p className="mt-4 max-w-md leading-relaxed text-side-muted">
                Raqam is a ledger-first project, designed to keep accounts,
                movements and reports consistent rather than simply displaying
                attractive charts.
              </p>
            </div>
            <div className="space-y-4 self-center">
              {[
                "Transfers are neither income nor expenses.",
                "Financial amounts use precise decimal arithmetic.",
                "Financial data is scoped to the authenticated owner.",
                "CSV imports and recurring posting are designed to prevent duplicate transactions.",
              ].map((item) => (
                <div
                  key={item}
                  className="flex items-start gap-3 border-b border-side-line pb-4 last:border-b-0 last:pb-0"
                >
                  <Check
                    className="mt-0.5 size-5 shrink-0 text-gold"
                    aria-hidden="true"
                  />
                  <p className="text-sm leading-relaxed text-side-fg sm:text-base">
                    {item}
                  </p>
                </div>
              ))}
            </div>
          </div>
          <div className="mt-5 grid gap-3 sm:grid-cols-2">
            <div className="flex items-start gap-3 rounded-xl border border-line bg-surface p-5">
              <LayoutDashboard
                className="mt-0.5 size-5 shrink-0 text-brand"
                aria-hidden="true"
              />
              <div>
                <h3 className="font-semibold">Designed for your devices</h3>
                <p className="mt-1 text-sm text-muted">
                  Responsive layout, light and dark themes, and
                  keyboard-accessible controls.
                </p>
              </div>
            </div>
            <div className="flex items-start gap-3 rounded-xl border border-line bg-surface p-5">
              <ArrowLeftRight
                className="mt-0.5 size-5 shrink-0 text-brand"
                aria-hidden="true"
              />
              <div>
                <h3 className="font-semibold">Manual entry, your control</h3>
                <p className="mt-1 text-sm text-muted">
                  PKR-first, single-owner tracking. Not a bank, payment service
                  or financial-advice platform.
                </p>
              </div>
            </div>
          </div>
        </section>

        <section
          id="about"
          aria-labelledby="about-title"
          className="scroll-mt-32 md:scroll-mt-20 border-y border-line bg-surface"
        >
          <div className="mx-auto grid max-w-7xl gap-12 px-5 py-16 sm:px-8 sm:py-20 lg:grid-cols-2 lg:px-12">
            <div>
              <h2
                id="about-title"
                className="text-3xl font-semibold tracking-tight sm:text-4xl"
              >
                About Raqam.
              </h2>
              <p className="mt-4 leading-relaxed text-muted">
                Raqam (رقم) means an amount or sum of money. It is a personal
                project built to make financial tracking more organized,
                accurate and approachable.
              </p>
              <p className="mt-4 leading-relaxed text-muted">
                The application uses React and TypeScript for the interface,
                ASP.NET Core and C# for the API, and PostgreSQL for persistent
                financial records.
              </p>
              <ul
                aria-label="Technology stack"
                className="mt-5 flex flex-wrap gap-2 text-sm text-muted"
              >
                {["React", "TypeScript", "ASP.NET Core", "PostgreSQL"].map(
                  (tech) => (
                    <li
                      key={tech}
                      className="rounded-md border border-line px-3 py-1.5"
                    >
                      {tech}
                    </li>
                  ),
                )}
              </ul>
              <a
                href={creator.repository}
                target="_blank"
                rel="noopener noreferrer"
                className="mt-6 inline-flex items-center gap-2 font-medium text-brand hover:underline"
              >
                Project on GitHub{" "}
                <ArrowUpRight className="size-4" aria-hidden="true" />
              </a>
              <p className="mt-5 text-sm leading-relaxed text-muted">
                Scheduled transactions and push delivery depend on the server
                being available; browser push also requires permission.
              </p>
            </div>
            <div className="rounded-xl border border-line bg-canvas p-6 sm:p-8">
              <p className="mb-4 text-sm font-medium text-muted">
                Designed & developed by
              </p>
              <div className="flex items-center gap-4">
                <span
                  className="flex size-14 shrink-0 items-center justify-center rounded-xl bg-side text-xl font-semibold text-gold"
                  aria-hidden="true"
                >
                  MA
                </span>
                <div>
                  <h3 className="text-2xl font-semibold tracking-tight">
                    {creator.name}
                  </h3>
                  <p className="text-sm text-muted">
                    Software developer · Creator of Raqam
                  </p>
                </div>
              </div>
              <p className="mt-5 leading-relaxed text-muted">
                Have feedback, questions about the project, or want to connect?
                Find the creator through the links below.
              </p>
              <CreatorLinks />
            </div>
          </div>
        </section>
        <section className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-6 px-5 py-12 sm:px-8 lg:px-12">
          <h2 className="text-2xl font-semibold tracking-tight">
            Your money. Your ledger.
          </h2>
          <Link to="/dashboard" className={actionClass}>
            Open dashboard <ArrowRight className="size-4" aria-hidden="true" />
          </Link>
        </section>
      </main>
      <footer className="bg-side text-side-muted">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-5 px-5 py-7 text-sm sm:px-8 lg:px-12">
          <Link to="/" aria-label="Raqam homepage">
            <Wordmark />
          </Link>
          <p>© 2026 Raqam. Created by {creator.name} with ❤️.</p>
          <a
            href={creator.github}
            target="_blank"
            rel="noopener noreferrer"
            className="inline-flex items-center gap-1 hover:text-side-fg"
          >
            GitHub <ArrowUpRight className="size-3" aria-hidden="true" />
          </a>
        </div>
      </footer>
    </div>
  );
}
