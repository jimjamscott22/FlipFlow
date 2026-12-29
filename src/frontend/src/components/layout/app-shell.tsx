import { LayoutDashboard, ListChecks, Package2, Plus, PlusSquare, Settings } from "lucide-react";
import { Link, NavLink, Outlet, useLocation } from "react-router-dom";
import { cn } from "@/lib/utils";

const navigation = [
  { to: "/dashboard", label: "Dashboard", icon: LayoutDashboard },
  { to: "/items", label: "My Items", icon: Package2, end: true },
  { to: "/items/new", label: "New Item", icon: PlusSquare },
  { to: "/listings", label: "Listings", icon: ListChecks },
  { to: "/settings", label: "Settings", icon: Settings },
];

export function AppShell() {
  const location = useLocation();
  // The floating button would duplicate the primary action on the intake screen itself.
  const showAddButton = location.pathname !== "/items/new";

  return (
    <div className="min-h-screen">
      <header className="border-b border-white/70 bg-white/70 backdrop-blur">
        <div className="container flex items-center py-3 sm:py-4">
          <div>
            <p className="text-xs font-semibold uppercase tracking-[0.28em] text-amber-500">FlipFlow</p>
            <h1 className="text-lg font-bold text-slate-900 sm:text-xl">Seller workspace</h1>
          </div>
        </div>
      </header>

      {/* pb-28 keeps content clear of the bottom tab bar on phones. */}
      <div className="container grid gap-6 py-5 pb-28 lg:grid-cols-[240px_1fr] lg:gap-8 lg:py-8 lg:pb-8">
        <aside className="hidden rounded-3xl border border-white/70 bg-white/80 p-3 shadow-panel lg:block">
          <nav className="space-y-1">
            {navigation.map(({ to, label, icon: Icon, end }) => (
              <NavLink
                key={to}
                to={to}
                end={end}
                className={({ isActive }) =>
                  cn(
                    "flex items-center gap-3 rounded-2xl px-4 py-3 text-sm font-medium text-slate-600 transition hover:bg-slate-100 hover:text-slate-900",
                    isActive && "bg-slate-900 text-white hover:bg-slate-900 hover:text-white",
                  )
                }
              >
                <Icon className="h-4 w-4" />
                <span>{label}</span>
              </NavLink>
            ))}
          </nav>
        </aside>

        <main className="min-w-0">
          <Outlet />
        </main>
      </div>

      {showAddButton ? (
        <Link
          aria-label="Add item"
          className="fixed bottom-20 right-4 z-30 flex h-14 items-center gap-2 rounded-full bg-amber-400 px-5 text-base font-semibold text-slate-950 shadow-lg transition active:scale-95 lg:hidden"
          to="/items/new"
        >
          <Plus className="h-5 w-5" />
          Add item
        </Link>
      ) : null}

      <nav
        aria-label="Primary"
        className="fixed inset-x-0 bottom-0 z-20 border-t border-slate-200 bg-white/95 pb-[env(safe-area-inset-bottom)] backdrop-blur lg:hidden"
      >
        <ul className="grid grid-cols-5">
          {navigation.map(({ to, label, icon: Icon, end }) => (
            <li key={to}>
              <NavLink
                to={to}
                end={end}
                className={({ isActive }) =>
                  cn(
                    "flex min-h-14 flex-col items-center justify-center gap-1 text-[11px] font-medium text-slate-500",
                    isActive && "text-slate-950",
                  )
                }
              >
                <Icon className="h-5 w-5" />
                <span>{label}</span>
              </NavLink>
            </li>
          ))}
        </ul>
      </nav>
    </div>
  );
}
