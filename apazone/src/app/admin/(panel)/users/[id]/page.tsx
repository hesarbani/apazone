"use client";
import Link from "next/link";
import { use, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowRight,
  KeyRound,
  LockKeyhole,
  ShieldCheck,
  UserRoundX,
} from "lucide-react";
import {
  adminApi,
  adminMutate,
  date,
  roleLabels,
  roleNames,
  type AdminUser,
  type AdminUserDetail,
} from "@/lib/admin-api";
import { ApiError } from "@/lib/api";
import { Empty, Failure, Loading } from "@/components/feedback";
import { AdminDialog } from "@/components/admin/dialog";
import { useAdmin } from "@/components/admin/shell";
type Action = {
  kind: "status" | "roles" | "revoke-sessions" | "unlock";
  user: AdminUser;
  key: string;
};
export default function UserPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = use(params);
  const { session, reauth } = useAdmin();
  const cache = useQueryClient();
  const [action, setAction] = useState<Action | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const query = useQuery({
    queryKey: ["admin", "user", id],
    queryFn: () =>
      adminApi<AdminUserDetail>(`/users/${encodeURIComponent(id)}`),
  });
  if (query.isPending) return <Loading />;
  if (query.error)
    return <Failure error={query.error} retry={() => void query.refetch()} />;
  const user = query.data.user;
  const self = session.username?.toLowerCase() === user.username.toLowerCase();
  const rolesWrite = session.permissions.includes("roles:write");
  const canWrite =
    session.permissions.includes("users:write") &&
    (!user.roles.length || rolesWrite);
  const open = (kind: Action["kind"]) => {
    setError("");
    setAction({ kind, user: { ...user }, key: crypto.randomUUID() });
  };
  const actionTitle =
    action?.kind === "roles"
      ? "تغییر نقش‌های مدیریتی"
      : action?.kind === "status"
        ? action.user.disabled
          ? "فعال‌سازی حساب"
          : "غیرفعال‌سازی حساب"
        : action?.kind === "unlock"
          ? "رفع قفل ورود"
          : "لغو همه نشست‌های کاربر";
  return (
    <>
      <Link className="back-link" href="/admin/users">
        <ArrowRight size={17} /> فهرست کاربران
      </Link>
      <div className="page-heading">
        <div>
          <div className="eyebrow">جزئیات حساب</div>
          <h1>
            <bdi>{user.username}</bdi>
          </h1>
          <p>
            <bdi>{user.email ?? "بدون ایمیل"}</bdi>
          </p>
        </div>
        <span className={`badge ${user.disabled ? "Revoked" : "Published"}`}>
          {user.disabled ? "غیرفعال" : "فعال"}
        </span>
      </div>
      {notice && (
        <p className="success" role="status">
          {notice}
        </p>
      )}
      <div className="admin-summary-grid">
        <section className="panel admin-summary">
          <h2>وضعیت و دسترسی‌ها</h2>
          <dl>
            <div>
              <dt>نقش‌ها</dt>
              <dd>
                {user.roles.length
                  ? user.roles.map((r) => roleLabels[r] ?? r).join("، ")
                  : "کاربر عادی"}
              </dd>
            </div>
            <div>
              <dt>ایمیل</dt>
              <dd>{user.emailConfirmed ? "تأیید شده" : "تأیید نشده"}</dd>
            </div>
            <div>
              <dt>احراز هویت دومرحله‌ای</dt>
              <dd>{user.mfaEnabled ? "فعال" : "فعال نشده"}</dd>
            </div>
            <div>
              <dt>قفل موقت تا</dt>
              <dd>{date(user.lockedUntil)}</dd>
            </div>
          </dl>
          <small className="muted">
            شناسه: <bdi>{user.id}</bdi>
          </small>
        </section>
        <section className="panel admin-summary">
          <h2>عملیات مدیریتی</h2>
          <p>
            تغییرات با دلیل ثبت می‌شوند. تغییر نقش یا وضعیت، نشست‌های قبلی کاربر
            را نامعتبر می‌کند.
          </p>
          <div className="admin-action-grid">
            {canWrite && (
              <>
                <button
                  className="secondary"
                  disabled={self}
                  onClick={() => open("status")}
                >
                  <UserRoundX size={17} />
                  {user.disabled ? "فعال‌سازی" : "غیرفعال‌سازی"}
                </button>
                <button
                  className="secondary"
                  onClick={() => open("revoke-sessions")}
                >
                  <KeyRound size={17} /> لغو نشست‌ها
                </button>
                <button className="secondary" onClick={() => open("unlock")}>
                  <LockKeyhole size={17} /> رفع قفل ورود
                </button>
              </>
            )}
            {rolesWrite && (
              <button
                className="secondary"
                disabled={self}
                onClick={() => open("roles")}
              >
                <ShieldCheck size={17} /> تغییر نقش‌ها
              </button>
            )}
          </div>
          {self && (
            <small>تغییر نقش و غیرفعال‌سازی حساب خودتان مجاز نیست.</small>
          )}
          {!canWrite && !rolesWrite && (
            <p className="muted">دسترسی این حساب فقط مشاهده است.</p>
          )}
        </section>
      </div>
      <section className="panel admin-memberships">
        <h2>عضویت در فضای ناشران</h2>
        {!query.data.memberships.length ? (
          <Empty title="عضویتی ثبت نشده" />
        ) : (
          <div className="table-scroll">
            <table>
              <caption className="sr-only">عضویت‌های ناشر</caption>
              <thead>
                <tr>
                  <th>ناشر</th>
                  <th>نقش ناشر</th>
                  <th>شناسه</th>
                </tr>
              </thead>
              <tbody>
                {query.data.memberships.map((m) => (
                  <tr key={m.publisherId}>
                    <td>{m.publisherName}</td>
                    <td>
                      <bdi>{m.role}</bdi>
                    </td>
                    <td>
                      <bdi>{m.publisherId}</bdi>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
      {action && (
        <AdminDialog
          title={actionTitle}
          onClose={() => setAction(null)}
          busy={busy}
        >
          <p>
            حساب هدف: <bdi>{action.user.username}</bdi>
          </p>
          {action.kind === "roles" && (
            <p>
              نقش مدیر کل دسترسی کامل دارد؛ نقش‌های دیگر را بر اساس مسئولیت
              انتخاب کنید.
            </p>
          )}
          {action.kind === "revoke-sessions" && (
            <p>کاربر برای ادامه استفاده باید دوباره وارد شود.</p>
          )}
          <form
            className="admin-form"
            onSubmit={async (e) => {
              e.preventDefault();
              const f = new FormData(e.currentTarget);
              const body = {
                reason: f.get("reason"),
                ...(action.kind === "status"
                  ? { disabled: !action.user.disabled }
                  : action.kind === "roles"
                    ? { roles: f.getAll("roles") }
                    : {}),
              };
              setBusy(true);
              setError("");
              try {
                await adminMutate(
                  `/users/${action.user.id}/${action.kind}`,
                  action.kind === "roles"
                    ? "PUT"
                    : action.kind === "status"
                      ? "PATCH"
                      : "POST",
                  body,
                  action.user.version,
                  action.key,
                );
                setNotice("عملیات انجام و در تاریخچه ثبت شد.");
                setAction(null);
                await cache.invalidateQueries({ queryKey: ["admin"] });
              } catch (e) {
                setError((e as Error).message);
                if (e instanceof ApiError && e.status === 428) reauth();
              } finally {
                setBusy(false);
              }
            }}
          >
            {action.kind === "roles" && (
              <fieldset>
                <legend>نقش‌های مدیریتی</legend>
                {roleNames.map((r) => (
                  <label className="admin-check" key={r}>
                    <input
                      type="checkbox"
                      name="roles"
                      value={r}
                      defaultChecked={action.user.roles.includes(r)}
                    />
                    {roleLabels[r]}
                  </label>
                ))}
              </fieldset>
            )}
            <label>
              دلیل عملیات
              <textarea
                name="reason"
                minLength={5}
                maxLength={1000}
                rows={3}
                required
                placeholder="دلیل مشخص و قابل پیگیری"
              />
            </label>
            {error && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            <div className="admin-form-actions">
              <button disabled={busy}>
                {busy ? "در حال انجام…" : "تأیید عملیات"}
              </button>
              <button
                type="button"
                className="secondary"
                disabled={busy}
                onClick={() => setAction(null)}
              >
                انصراف
              </button>
            </div>
          </form>
        </AdminDialog>
      )}
    </>
  );
}
