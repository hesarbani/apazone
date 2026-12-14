"use client";
import Link from "next/link";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Boxes, Plus, Search } from "lucide-react";
import { usePublisher } from "@/components/console-shell";
import { Empty, Failure, Loading } from "@/components/feedback";
import {
  api,
  publisherPath,
  faNumber,
  stateLabels,
  type Page,
  type StoreApp,
} from "@/lib/api";
export default function AppsPage() {
  const publisher = usePublisher();
  const [search, setSearch] = useState("");
  const [draft, setDraft] = useState("");
  const [page, setPage] = useState(1);
  const apps = useQuery({
    queryKey: ["apps", publisher.id, search, page],
    queryFn: () =>
      api<Page<StoreApp>>(
        `${publisherPath(publisher.id)}/apps?search=${encodeURIComponent(search)}&page=${page}`,
      ),
  });
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">برنامه‌های فضای کاری</div>
          <h1>مدیریت برنامه‌ها</h1>
          <p>پیش‌نویس‌ها و اطلاعات برنامه‌های خود را مدیریت کنید.</p>
        </div>
        <Link className="button" href="/console/apps/new">
          <Plus size={18} /> افزودن برنامه
        </Link>
      </div>
      <section className="panel">
        <div className="table-toolbar">
          <form
            className="search"
            onSubmit={(e) => {
              e.preventDefault();
              setPage(1);
              setSearch(draft);
            }}
          >
            <Search size={18} />
            <input
              aria-label="جست‌وجوی برنامه‌ها"
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              maxLength={100}
              placeholder="نام یا شناسهٔ برنامه…"
            />
            <button className="text-button">جست‌وجو</button>
          </form>
          <span className="muted">
            {apps.data ? `${faNumber(apps.data.total)} برنامه` : ""}
          </span>
        </div>
        {apps.isPending ? (
          <Loading />
        ) : apps.error ? (
          <Failure error={apps.error} retry={() => void apps.refetch()} />
        ) : !apps.data.items.length ? (
          <Empty
            title={
              search ? "نتیجه‌ای پیدا نشد" : "اولین برنامه‌تان را اضافه کنید"
            }
          >
            <p>پس از ثبت برنامه، می‌توانید صفحهٔ فروشگاه آن را تکمیل کنید.</p>
            <Link className="button" href="/console/apps/new">
              افزودن برنامه
            </Link>
          </Empty>
        ) : (
          <>
            <div className="table-scroll">
              <table>
                <caption className="sr-only">برنامه‌های ناشر</caption>
                <thead>
                  <tr>
                    <th>نام برنامه</th>
                    <th>پلتفرم</th>
                    <th>دسته‌بندی</th>
                    <th>وضعیت</th>
                    <th>آخرین ویرایش</th>
                    <th>عملیات</th>
                  </tr>
                </thead>
                <tbody>
                  {apps.data.items.map((app) => (
                    <tr key={app.id}>
                      <td>
                        <div className="app-cell">
                          <span className="app-icon">
                            <Boxes size={21} />
                          </span>
                          <div>
                            <strong>{app.title}</strong>
                            <small dir="ltr">{app.identity}</small>
                          </div>
                        </div>
                      </td>
                      <td>
                        <bdi>{app.platform}</bdi>
                      </td>
                      <td>{app.category}</td>
                      <td>
                        <span className={`badge ${app.state}`}>
                          {stateLabels[app.state]}
                        </span>
                      </td>
                      <td>
                        {new Intl.DateTimeFormat("fa-IR", {
                          timeZone: "Asia/Tehran",
                        }).format(
                          new Date(
                            app.updatedAt +
                              (app.updatedAt.endsWith("Z") ? "" : "Z"),
                          ),
                        )}
                      </td>
                      <td>
                        <Link
                          className="secondary small-button"
                          href={`/console/apps/${app.id}`}
                        >
                          ویرایش
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="pagination">
              <button
                className="secondary"
                disabled={page === 1}
                onClick={() => setPage((p) => p - 1)}
              >
                قبلی
              </button>
              <span>صفحهٔ {faNumber(page)}</span>
              <button
                className="secondary"
                disabled={page * apps.data.pageSize >= apps.data.total}
                onClick={() => setPage((p) => p + 1)}
              >
                بعدی
              </button>
            </div>
          </>
        )}
      </section>
    </>
  );
}
