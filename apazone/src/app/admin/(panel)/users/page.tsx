"use client";
import Link from "next/link";
import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Users } from "lucide-react";
import {
  adminApi,
  adminMutate,
  roleLabels,
  roleNames,
  type AdminUser,
} from "@/lib/admin-api";
import { ApiError, type Page } from "@/lib/api";
import { Empty, Failure, Loading } from "@/components/feedback";
import { AdminSearch, AdminPagination } from "@/components/admin/list-controls";
import { AdminDialog } from "@/components/admin/dialog";
import { useAdmin } from "@/components/admin/shell";
export default function UsersPage() {
  const { session, reauth } = useAdmin();
  const cache = useQueryClient();
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const [disabled, setDisabled] = useState("");
  const [role, setRole] = useState("");
  const [create, setCreate] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const query = useQuery({
    queryKey: ["admin", "users", search, page, disabled, role],
    queryFn: () =>
      adminApi<Page<AdminUser>>(
        `/users?search=${encodeURIComponent(search)}&page=${page}${disabled ? `&disabled=${disabled}` : ""}${role ? `&role=${encodeURIComponent(role)}` : ""}`,
      ),
  });
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">حساب‌ها و دسترسی‌های پلتفرم</div>
          <h1>مدیریت کاربران</h1>
          <p>وضعیت حساب، نقش مدیریتی و نشست‌های کاربران را مدیریت کنید.</p>
        </div>
        {session.permissions.includes("users:write") && (
          <button
            onClick={() => {
              setError("");
              setCreate(crypto.randomUUID());
            }}
          >
            <Plus size={18} /> ساخت کاربر
          </button>
        )}
      </div>
      <section className="panel">
        <AdminSearch
          onSearch={(v) => {
            setSearch(v);
            setPage(1);
          }}
        >
          <div className="admin-filters">
            <label className="sr-only" htmlFor="user-status">
              وضعیت کاربر
            </label>
            <select
              id="user-status"
              value={disabled}
              onChange={(e) => {
                setDisabled(e.target.value);
                setPage(1);
              }}
            >
              <option value="">همه وضعیت‌ها</option>
              <option value="false">فعال</option>
              <option value="true">غیرفعال</option>
            </select>
            <label className="sr-only" htmlFor="user-role">
              نقش مدیریتی
            </label>
            <select
              id="user-role"
              value={role}
              onChange={(e) => {
                setRole(e.target.value);
                setPage(1);
              }}
            >
              <option value="">همه نقش‌ها</option>
              {roleNames.map((r) => (
                <option key={r} value={r}>
                  {roleLabels[r]}
                </option>
              ))}
            </select>
          </div>
        </AdminSearch>
        {query.isPending ? (
          <Loading />
        ) : query.error ? (
          <Failure error={query.error} retry={() => void query.refetch()} />
        ) : !query.data.items.length ? (
          <Empty title="کاربری پیدا نشد" />
        ) : (
          <>
            <div className="table-scroll">
              <table>
                <caption className="sr-only">فهرست کاربران سیستم</caption>
                <thead>
                  <tr>
                    <th>حساب کاربری</th>
                    <th>نقش‌ها</th>
                    <th>وضعیت</th>
                    <th>تأیید دومرحله‌ای</th>
                    <th>عملیات</th>
                  </tr>
                </thead>
                <tbody>
                  {query.data.items.map((u) => (
                    <tr key={u.id}>
                      <td>
                        <div className="app-cell">
                          <span className="app-icon">
                            <Users size={20} />
                          </span>
                          <div>
                            <strong dir="ltr">{u.username}</strong>
                            <small dir="ltr">{u.email ?? "بدون ایمیل"}</small>
                          </div>
                        </div>
                      </td>
                      <td>
                        {u.roles.length ? (
                          u.roles.map((r) => (
                            <span className="badge" key={r}>
                              {roleLabels[r] ?? r}
                            </span>
                          ))
                        ) : (
                          <span className="muted">کاربر عادی</span>
                        )}
                      </td>
                      <td>
                        <span
                          className={`badge ${u.disabled ? "Revoked" : "Published"}`}
                        >
                          {u.disabled ? "غیرفعال" : "فعال"}
                        </span>
                      </td>
                      <td>{u.mfaEnabled ? "فعال" : "فعال نشده"}</td>
                      <td>
                        <Link
                          className="secondary small-button"
                          href={`/admin/users/${u.id}`}
                        >
                          مشاهده و مدیریت
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <AdminPagination
              page={page}
              size={query.data.pageSize}
              total={query.data.total}
              onPage={setPage}
            />
          </>
        )}
      </section>
      {create && (
        <AdminDialog
          title="ساخت حساب کاربری"
          busy={busy}
          onClose={() => setCreate(null)}
        >
          <p>
            حساب جدید، کاربر عادی است و نقش مدیریتی ندارد. تأیید ایمیل به‌صورت
            خودکار انجام نمی‌شود.
          </p>
          <form
            className="admin-form"
            onSubmit={async (e) => {
              e.preventDefault();
              const f = new FormData(e.currentTarget);
              setBusy(true);
              setError("");
              try {
                await adminMutate(
                  "/users",
                  "POST",
                  {
                    username: f.get("username"),
                    email: f.get("email"),
                    password: f.get("password"),
                    reason: f.get("reason"),
                  },
                  undefined,
                  create,
                );
                await cache.invalidateQueries({ queryKey: ["admin", "users"] });
                await cache.invalidateQueries({
                  queryKey: ["admin", "dashboard"],
                });
                setCreate(null);
              } catch (e) {
                setError((e as Error).message);
                if (e instanceof ApiError && e.status === 428) reauth();
              } finally {
                setBusy(false);
              }
            }}
          >
            <label>
              نام کاربری
              <input
                name="username"
                dir="ltr"
                minLength={3}
                maxLength={100}
                autoComplete="off"
                required
              />
            </label>
            <label>
              ایمیل
              <input
                name="email"
                type="email"
                dir="ltr"
                maxLength={254}
                required
              />
            </label>
            <label>
              رمز اولیه
              <input
                name="password"
                type="password"
                dir="ltr"
                minLength={12}
                maxLength={128}
                autoComplete="new-password"
                required
              />
              <small>
                حداقل ۱۲ نویسه شامل حروف بزرگ و کوچک، عدد و نشانه؛ رمز را فقط به
                صاحب حساب تحویل دهید.
              </small>
            </label>
            <label>
              دلیل ایجاد حساب
              <textarea
                name="reason"
                minLength={5}
                maxLength={1000}
                rows={3}
                required
              />
            </label>
            {error && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            <div className="admin-form-actions">
              <button disabled={busy}>
                {busy ? "در حال ساخت…" : "ساخت کاربر عادی"}
              </button>
              <button
                type="button"
                className="secondary"
                disabled={busy}
                onClick={() => setCreate(null)}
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
