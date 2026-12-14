"use client";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { createContext, useContext, useEffect, useState } from "react";
import {
  Boxes,
  ChartNoAxesCombined,
  House,
  LogOut,
  Menu,
  Plus,
  Store,
  X,
} from "lucide-react";
import { api, mutate, type Publisher, type Session } from "@/lib/api";
import { Empty, Failure, Loading } from "./feedback";
const PublisherContext = createContext<Publisher | null>(null);
export function usePublisher() {
  const value = useContext(PublisherContext);
  if (!value) throw new Error("ناشر انتخاب نشده است.");
  return value;
}
export function ConsoleShell({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const path = usePathname();
  const cache = useQueryClient();
  const [selected, setSelected] = useState("");
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const session = useQuery({
    queryKey: ["session"],
    queryFn: () => api<Session>("/auth/session"),
  });
  const publishers = useQuery({
    queryKey: ["publishers"],
    queryFn: () => api<Publisher[]>("/developer/publishers"),
    enabled: session.data?.authenticated === true,
  });
  useEffect(() => {
    if (session.data && !session.data.authenticated) router.replace("/login");
  }, [session.data, router]);
  const active =
    publishers.data?.find((p) => p.id === selected) ?? publishers.data?.[0];
  const links = [
    { href: "/console", label: "داشبورد", icon: House },
    { href: "/console/apps", label: "مدیریت برنامه‌ها", icon: Boxes },
    { href: "/console/apps/new", label: "افزودن برنامه", icon: Plus },
  ];
  if (session.error)
    return (
      <main id="main">
        <Failure error={session.error} retry={() => void session.refetch()} />
      </main>
    );
  if (!session.data?.authenticated || publishers.isPending)
    return (
      <main id="main">
        <Loading />
      </main>
    );
  if (publishers.error)
    return (
      <main id="main">
        <Failure
          error={publishers.error}
          retry={() => void publishers.refetch()}
        />
      </main>
    );
  return (
    <div className="console-layout">
      <aside className={`sidebar ${open ? "is-open" : ""}`}>
        <div className="sidebar-top">
          <Link className="brand" href="/console">
            APAZONE <span>Studio</span>
          </Link>
          <button
            className="icon-button mobile-only"
            aria-label="بستن منو"
            onClick={() => setOpen(false)}
          >
            <X />
          </button>
        </div>
        <div className="workspace-label">فضای کاری ناشر</div>
        {active && (
          <select
            aria-label="انتخاب ناشر"
            value={active.id}
            onChange={(e) => setSelected(e.target.value)}
          >
            {publishers.data?.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        )}
        <nav aria-label="ناوبری استودیو">
          {links.map(({ href, label, icon: Icon }) => (
            <Link
              key={href}
              href={href}
              onClick={() => setOpen(false)}
              className={path === href ? "active" : ""}
            >
              <Icon size={19} />
              {label}
            </Link>
          ))}
        </nav>
        <div className="sidebar-bottom">
          <Link href="/">
            <Store size={18} /> مشاهده فروشگاه
          </Link>
          <div className="account">
            <span className="avatar">ا</span>
            <div>
              <strong>
                {session.data.isAdmin ? "مدیر آپازون" : "حساب توسعه‌دهنده"}
              </strong>
              <small dir="ltr">
                {session.data.email ?? session.data.username}
              </small>
            </div>
          </div>
          <button
            className="text-button"
            disabled={busy}
            onClick={async () => {
              setBusy(true);
              try {
                await mutate("/auth/logout", "POST");
                cache.clear();
                router.replace("/login");
              } catch (e) {
                setError((e as Error).message);
              } finally {
                setBusy(false);
              }
            }}
          >
            <LogOut size={17} /> خروج از حساب
          </button>
        </div>
      </aside>
      {open && (
        <button
          className="scrim"
          aria-label="بستن منو"
          onClick={() => setOpen(false)}
        />
      )}
      <div className="console-body">
        <header className="console-header">
          <button
            className="icon-button mobile-only"
            aria-label="باز کردن منو"
            aria-expanded={open}
            onClick={() => setOpen(true)}
          >
            <Menu />
          </button>
          <span>
            <ChartNoAxesCombined size={17} /> استودیو توسعه‌دهندگان آپازون
          </span>
          <span className="header-date">
            {new Intl.DateTimeFormat("fa-IR", {
              dateStyle: "long",
              timeZone: "Asia/Tehran",
            }).format(new Date())}
          </span>
        </header>
        <main id="main" className="console-main">
          {error && (
            <p role="alert" className="error">
              {error}
            </p>
          )}
          {!active ? (
            <section className="panel onboarding">
              <Empty title="فضای کاری خود را بسازید">
                <p>برای ثبت نخستین برنامه، نام ناشر یا تیم خود را وارد کنید.</p>
              </Empty>
              <form
                onSubmit={async (e) => {
                  e.preventDefault();
                  const name = new FormData(e.currentTarget).get("name");
                  setBusy(true);
                  setError("");
                  try {
                    await mutate("/developer/publishers", "POST", { name });
                    await cache.invalidateQueries({ queryKey: ["publishers"] });
                  } catch (e) {
                    setError((e as Error).message);
                  } finally {
                    setBusy(false);
                  }
                }}
              >
                <label>
                  نام ناشر
                  <input
                    name="name"
                    minLength={2}
                    maxLength={120}
                    required
                    placeholder="نام شما یا تیم توسعه‌دهنده"
                  />
                </label>
                <button disabled={busy}>
                  {busy ? "در حال ساخت…" : "ساخت فضای کاری"}
                </button>
              </form>
            </section>
          ) : (
            <PublisherContext.Provider value={active}>
              {children}
            </PublisherContext.Provider>
          )}
        </main>
      </div>
    </div>
  );
}
