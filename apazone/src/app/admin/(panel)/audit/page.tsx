"use client";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { adminApi, date, type AdminAudit } from "@/lib/admin-api";
import type { Page } from "@/lib/api";
import { Empty, Failure, Loading } from "@/components/feedback";
import { AdminPagination } from "@/components/admin/list-controls";
const labels: Record<string, string> = {
  "user.created": "ایجاد کاربر",
  "user.status_changed": "تغییر وضعیت",
  "user.roles_changed": "تغییر نقش‌ها",
  "user.sessions_revoked": "لغو نشست‌ها",
  "user.unlocked": "رفع قفل ورود",
  "auth.login_succeeded": "ورود موفق",
  "auth.login_failed": "ورود ناموفق",
  "auth.mfa_failed": "کد تأیید نامعتبر",
  "auth.mfa_enabled": "فعال‌سازی MFA",
  "auth.reauthenticated": "تأیید مجدد هویت",
  "auth.recovery_regenerated": "تولید کد بازیابی",
};
export default function Audit() {
  const [action, setAction] = useState("");
  const [actor, setActor] = useState("");
  const [draft, setDraft] = useState("");
  const [page, setPage] = useState(1);
  const q = useQuery({
    queryKey: ["admin", "audit", action, actor, page],
    queryFn: () =>
      adminApi<Page<AdminAudit>>(
        `/audit?page=${page}${action ? `&action=${encodeURIComponent(action)}` : ""}${actor ? `&actor=${encodeURIComponent(actor)}` : ""}`,
      ),
  });
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">ثبت قابل پیگیری عملیات</div>
          <h1>تاریخچه مدیریت</h1>
          <p>
            رویدادهای امنیتی و تغییرات کاربران؛ این سوابق از پنل قابل حذف یا
            ویرایش نیستند.
          </p>
        </div>
      </div>
      <section className="panel">
        <div className="table-toolbar">
          <select
            aria-label="نوع عملیات"
            value={action}
            onChange={(e) => {
              setAction(e.target.value);
              setPage(1);
            }}
          >
            <option value="">همه عملیات</option>
            {Object.entries(labels).map(([v, l]) => (
              <option value={v} key={v}>
                {l}
              </option>
            ))}
          </select>
          <form
            className="admin-actor-filter"
            onSubmit={(e) => {
              e.preventDefault();
              setActor(draft.trim());
              setPage(1);
            }}
          >
            <input
              aria-label="شناسه کاربر انجام‌دهنده"
              dir="ltr"
              placeholder="شناسه انجام‌دهنده (UUID)"
              value={draft}
              pattern="[0-9a-fA-F-]{36}"
              onChange={(e) => setDraft(e.target.value)}
              maxLength={36}
            />
            <button className="secondary">اعمال</button>
          </form>
        </div>
        {q.isPending ? (
          <Loading />
        ) : q.error ? (
          <Failure error={q.error} retry={() => void q.refetch()} />
        ) : !q.data.items.length ? (
          <Empty title="رویدادی پیدا نشد" />
        ) : (
          <>
            <div className="table-scroll">
              <table>
                <caption className="sr-only">سوابق عملیات مدیران</caption>
                <thead>
                  <tr>
                    <th>زمان</th>
                    <th>عملیات</th>
                    <th>انجام‌دهنده / هدف</th>
                    <th>دلیل و تغییرات</th>
                    <th>پیگیری</th>
                  </tr>
                </thead>
                <tbody>
                  {q.data.items.map((a) => (
                    <tr key={a.id}>
                      <td>{date(a.createdAt)}</td>
                      <td>{labels[a.action] ?? a.action}</td>
                      <td>
                        <bdi className="admin-block">
                          {a.actorId === "00000000-0000-0000-0000-000000000000"
                            ? "ناشناس"
                            : a.actorId}
                        </bdi>
                        {a.targetId && (
                          <small className="admin-block" dir="ltr">
                            {a.targetId}
                          </small>
                        )}
                      </td>
                      <td className="admin-audit-reason">
                        <p>{a.reason}</p>
                        {a.changes !== "{}" && (
                          <details>
                            <summary>جزئیات تغییر</summary>
                            <pre dir="ltr">{a.changes}</pre>
                          </details>
                        )}
                      </td>
                      <td>
                        <bdi>{a.traceId}</bdi>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <AdminPagination
              page={page}
              size={q.data.pageSize}
              total={q.data.total}
              onPage={setPage}
            />
          </>
        )}
      </section>
    </>
  );
}
