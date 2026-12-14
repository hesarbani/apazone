"use client";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { createContext, useContext, useEffect, useState } from "react";
import {
  Activity,
  Boxes,
  Building2,
  House,
  KeyRound,
  LogOut,
  Menu,
  ShieldCheck,
  Users,
  X,
} from "lucide-react";
import { adminApi, adminMutate, type AdminSession } from "@/lib/admin-api";
import { Failure, Loading } from "@/components/feedback";
import { AdminDialog } from "./dialog";
const Context = createContext<{
  session: AdminSession;
  reauth: () => void;
} | null>(null);
export function useAdmin() {
  const value = useContext(Context);
  if (!value) throw new Error("Admin session missing");
  return value;
}
export function Denied() {
  return (
    <section className="panel feedback">
      <ShieldCheck size={36} />
      <h1>دسترسی محدود است</h1>
      <p>نقش حساب شما اجازه مشاهده این بخش را ندارد.</p>
      <Link className="secondary" href="/admin">
        بازگشت به داشبورد
      </Link>
    </section>
  );
}
export function AdminShell({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const path = usePathname();
  const cache = useQueryClient();
  const [menu, setMenu] = useState(false);
  const [reauth, setReauth] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const session = useQuery({
    queryKey: ["admin", "session"],
    queryFn: () => adminApi<AdminSession>("/auth/session"),
    retry: false,
    staleTime: 0,
    refetchInterval: 30000,
  });
  useEffect(() => {
    if (session.data && !session.data.authenticated) {
      cache.removeQueries({
        predicate: (q) =>
          q.queryKey[0] === "admin" && q.queryKey[1] !== "session",
      });
      router.replace("/admin/login");
    }
  }, [session.data, router, cache]);
  const links = [
    {
      href: "/admin",
      label: "نمای کلی",
      icon: House,
      permission: "dashboard:read",
    },
    {
      href: "/admin/users",
      label: "کاربران و دسترسی‌ها",
      icon: Users,
      permission: "users:read",
    },
    {
      href: "/admin/publishers",
      label: "ناشران",
      icon: Building2,
      permission: "publishers:read",
    },
    {
      href: "/admin/apps",
      label: "برنامه‌ها",
      icon: Boxes,
      permission: "apps:read",
    },
    {
      href: "/admin/audit",
      label: "تاریخچه عملیات",
      icon: Activity,
      permission: "audit:read",
    },
    {
      href: "/admin/security",
      label: "امنیت حساب",
      icon: KeyRound,
      permission: "dashboard:read",
    },
  ];
  const required =
    links.find((x) => x.href !== "/admin" && path.startsWith(x.href))
      ?.permission ?? "dashboard:read";
  if (session.error)
    return (
      <main id="main">
        <Failure error={session.error} retry={() => void session.refetch()} />
      </main>
    );
  if (!session.data?.authenticated)
    return (
      <main id="main">
        <Loading />
      </main>
    );
  return (
    <Context.Provider
      value={{
        session: session.data,
        reauth: () => {
          setError("");
          setReauth(true);
        },
      }}
    >
      <div className="console-layout admin-root">
        <aside className={`sidebar ${menu ? "is-open" : ""}`}>
          <div className="sidebar-top">
            <Link className="brand" href="/admin">
              APAZONE <span>Admin</span>
            </Link>
            <button
              type="button"
              className="icon-button mobile-only"
              aria-label="بستن منو"
              onClick={() => setMenu(false)}
            >
              <X />
            </button>
          </div>
          <div className="admin-space">
            <ShieldCheck size={18} />
            <span>مدیریت کل سیستم</span>
          </div>
          <nav aria-label="بخش‌های مدیریت">
            {links
              .filter((x) => session.data.permissions.includes(x.permission))
              .map(({ href, label, icon: Icon }) => (
                <Link
                  key={href}
                  href={href}
                  className={
                    path === href ||
                    (href !== "/admin" && path.startsWith(href + "/"))
                      ? "active"
                      : ""
                  }
                  onClick={() => setMenu(false)}
                >
                  <Icon size={19} />
                  {label}
                </Link>
              ))}
          </nav>
          <div className="sidebar-bottom">
            <div className="account">
              <span className="avatar">
                <ShieldCheck size={18} />
              </span>
              <div>
                <strong>نشست مدیریت</strong>
                <small dir="ltr">{session.data.username}</small>
              </div>
            </div>
            <button
              className="text-button"
              disabled={busy}
              onClick={async () => {
                setBusy(true);
                try {
                  await adminMutate("/auth/logout", "POST", {});
                  cache.removeQueries({
                    predicate: (q) => q.queryKey[0] === "admin",
                  });
                  router.replace("/admin/login");
                } catch (e) {
                  setError((e as Error).message);
                } finally {
                  setBusy(false);
                }
              }}
            >
              <LogOut size={17} /> خروج مدیریت
            </button>
          </div>
        </aside>
        {menu && (
          <button
            className="scrim"
            type="button"
            aria-label="بستن منو"
            onClick={() => setMenu(false)}
          />
        )}
        <div className="console-body">
          <header className="console-header">
            <button
              className="icon-button mobile-only"
              type="button"
              aria-label="باز کردن منو"
              aria-expanded={menu}
              onClick={() => setMenu(true)}
            >
              <Menu />
            </button>
            <span>
              <ShieldCheck size={17} /> پنل مستقل مدیریت آپازون
            </span>
            <button
              className="secondary small-button"
              type="button"
              onClick={() => {
                setError("");
                setReauth(true);
              }}
            >
              تأیید مجدد هویت
            </button>
          </header>
          <main id="main" className="console-main">
            {error && !reauth && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            {session.data.permissions.includes(required) ? (
              children
            ) : (
              <Denied />
            )}
          </main>
        </div>
      </div>
      {reauth && (
        <AdminDialog
          title="تأیید مجدد هویت"
          onClose={() => setReauth(false)}
          busy={busy}
        >
          <p>
            رمز عبور را وارد کنید. اگر ورود دومرحله‌ای فعال است، کد تازه یا کد
            بازیابی را هم وارد کنید.
          </p>
          <form
            className="admin-form"
            onSubmit={async (e) => {
              e.preventDefault();
              const f = new FormData(e.currentTarget);
              setBusy(true);
              setError("");
              try {
                await adminMutate("/auth/reauth", "POST", {
                  password: f.get("password"),
                  code: f.get("code") || null,
                  recoveryCode: f.get("recovery") || null,
                });
                await session.refetch();
                setReauth(false);
              } catch (e) {
                setError((e as Error).message);
              } finally {
                setBusy(false);
              }
            }}
          >
            <label>
              رمز عبور
              <input
                name="password"
                type="password"
                autoComplete="current-password"
                maxLength={128}
                required
              />
            </label>
            <label>
              کد تازه برنامه احراز هویت
              <input
                name="code"
                dir="ltr"
                inputMode="numeric"
                pattern="[0-9]{6}"
                maxLength={6}
                autoComplete="one-time-code"
              />
            </label>
            <label>
              یا کد بازیابی
              <input
                name="recovery"
                dir="ltr"
                maxLength={100}
                autoComplete="off"
              />
            </label>
            {error && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            <button disabled={busy}>
              {busy ? "در حال بررسی…" : "تأیید هویت"}
            </button>
          </form>
        </AdminDialog>
      )}
    </Context.Provider>
  );
}
