"use client";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  ArrowUpLeft,
  Boxes,
  CheckCircle2,
  Clock3,
  FilePenLine,
  Plus,
} from "lucide-react";
import { usePublisher } from "@/components/console-shell";
import { api, publisherPath, faNumber, type Dashboard } from "@/lib/api";
import { Failure, Loading } from "@/components/feedback";
export default function DashboardPage() {
  const publisher = usePublisher();
  const data = useQuery({
    queryKey: ["dashboard", publisher.id],
    queryFn: () => api<Dashboard>(`${publisherPath(publisher.id)}/dashboard`),
  });
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">نمای کلی فضای کاری</div>
          <h1>سلام، {publisher.name}</h1>
          <p>وضعیت برنامه‌ها و قدم بعدی انتشار را اینجا دنبال کنید.</p>
        </div>
        <Link className="button" href="/console/apps/new">
          <Plus size={18} /> افزودن برنامه
        </Link>
      </div>
      {data.isPending ? (
        <Loading />
      ) : data.error ? (
        <Failure error={data.error} retry={() => void data.refetch()} />
      ) : (
        <div className="metrics">
          {[
            { label: "همه برنامه‌ها", value: data.data.totalApps, icon: Boxes },
            {
              label: "پیش‌نویس‌ها",
              value: data.data.draftApps,
              icon: FilePenLine,
            },
            {
              label: "در حال بررسی",
              value: data.data.inReviewApps,
              icon: Clock3,
            },
            {
              label: "منتشرشده",
              value: data.data.publishedApps,
              icon: CheckCircle2,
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
      )}
      <div className="dashboard-grid">
        <section className="panel getting-started">
          <div className="eyebrow">از ایده تا صفحهٔ فروشگاه</div>
          <h2>
            برنامهٔ بعدی شما،
            <br />
            از همین‌جا شروع می‌شود.
          </h2>
          <p>
            اطلاعات برنامه را ثبت کنید، پیش‌نویس را کامل کنید و برای انتشار
            آماده شوید.
          </p>
          <Link className="button" href="/console/apps">
            مدیریت برنامه‌ها <ArrowUpLeft size={18} />
          </Link>
        </section>
        <section className="panel checklist">
          <h2>مسیر آماده‌سازی برنامه</h2>
          <ol>
            <li>
              <span>۱</span>
              <div>
                <strong>ساخت فضای کاری</strong>
                <p>ناشر شما ساخته شده است.</p>
              </div>
              <CheckCircle2 className="success" size={19} />
            </li>
            <li>
              <span>۲</span>
              <div>
                <strong>ثبت برنامه</strong>
                <p>نام، شناسه و پلتفرم را مشخص کنید.</p>
              </div>
            </li>
            <li>
              <span>۳</span>
              <div>
                <strong>تکمیل صفحهٔ فروشگاه</strong>
                <p>توضیحات برنامه را در پیش‌نویس ذخیره کنید.</p>
              </div>
            </li>
          </ol>
        </section>
      </div>
    </>
  );
}
