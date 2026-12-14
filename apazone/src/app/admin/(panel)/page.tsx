"use client";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { Boxes, Building2, Clock3, ShieldCheck, Users } from "lucide-react";
import { adminApi, type AdminDashboard } from "@/lib/admin-api";
import { faNumber } from "@/lib/api";
import { Failure, Loading } from "@/components/feedback";
import { useAdmin } from "@/components/admin/shell";
export default function Dashboard() {
  const { session } = useAdmin();
  const query = useQuery({
    queryKey: ["admin", "dashboard"],
    queryFn: () => adminApi<AdminDashboard>("/dashboard"),
    refetchInterval: 60000,
  });
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">دید یکپارچهٔ سیستم</div>
          <h1>مدیریت کل آپازون</h1>
          <p>وضعیت واقعی کاربران، ناشران و برنامه‌های ثبت‌شده.</p>
        </div>
        <span className="admin-pill">
          <ShieldCheck size={16} /> تأیید دومرحله‌ای فعال
        </span>
      </div>
      {query.isPending ? (
        <Loading />
      ) : query.error ? (
        <Failure error={query.error} retry={() => void query.refetch()} />
      ) : (
        <>
          <div className="metrics">
            {[
              { label: "کاربران", value: query.data.users, icon: Users },
              {
                label: "ناشران",
                value: query.data.publishers,
                icon: Building2,
              },
              { label: "برنامه‌ها", value: query.data.apps, icon: Boxes },
              {
                label: "رویدادهای در صف",
                value: query.data.pendingEvents,
                icon: Clock3,
              },
            ].map(({ label, value, icon: Icon }) => (
              <article className="panel metric" key={label}>
                <div>
                  <span>{label}</span>
                  <strong>{faNumber(value)}</strong>
                </div>
                <span className="metric-icon">
                  <Icon />
                </span>
              </article>
            ))}
          </div>
          <div className="admin-summary-grid">
            <section className="panel admin-summary">
              <h2>وضعیت کاربران</h2>
              <dl>
                <div>
                  <dt>کاربران غیرفعال</dt>
                  <dd>{faNumber(query.data.disabledUsers)}</dd>
                </div>
                <div>
                  <dt>حساب‌های دارای نقش مدیریتی</dt>
                  <dd>{faNumber(query.data.staff)}</dd>
                </div>
              </dl>
              {session.permissions.includes("users:read") && (
                <Link className="secondary" href="/admin/users">
                  مشاهده کاربران
                </Link>
              )}
            </section>
            <section className="panel admin-summary">
              <h2>وضعیت برنامه‌ها</h2>
              <dl>
                <div>
                  <dt>پیش‌نویس</dt>
                  <dd>{faNumber(query.data.draftApps)}</dd>
                </div>
                <div>
                  <dt>منتشرشده</dt>
                  <dd>{faNumber(query.data.publishedApps)}</dd>
                </div>
              </dl>
              {session.permissions.includes("apps:read") && (
                <Link className="secondary" href="/admin/apps">
                  مشاهده برنامه‌ها
                </Link>
              )}
            </section>
          </div>
        </>
      )}
    </>
  );
}
