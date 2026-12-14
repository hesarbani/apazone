"use client";
import { useState } from "react";
import Link from "next/link";
import { useAdmin } from "@/components/admin/shell";
import { useQuery } from "@tanstack/react-query";
import { adminApi, date, type AdminApp } from "@/lib/admin-api";
import { stateLabels, type Page } from "@/lib/api";
import { Empty, Failure, Loading } from "@/components/feedback";
import { AdminSearch, AdminPagination } from "@/components/admin/list-controls";
export default function Apps() {
  const { session } = useAdmin();
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const q = useQuery({
    queryKey: ["admin", "apps", search, page],
    queryFn: () =>
      adminApi<Page<AdminApp>>(
        `/apps?search=${encodeURIComponent(search)}&page=${page}`,
      ),
  });
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">نمای سراسری برنامه‌ها</div>
          <h1>برنامه‌های آپازون</h1>
          <p>برنامه‌ها، منابع و نسخه‌های منتشرشده را مدیریت کنید.</p>
        </div>
        {session.permissions.includes("apps:write") && (
          <Link className="button" href="/admin/apps/new">
            افزودن و انتشار برنامه
          </Link>
        )}
      </div>
      <section className="panel">
        <AdminSearch
          onSearch={(v) => {
            setSearch(v);
            setPage(1);
          }}
        />
        {q.isPending ? (
          <Loading />
        ) : q.error ? (
          <Failure error={q.error} retry={() => void q.refetch()} />
        ) : !q.data.items.length ? (
          <Empty title="برنامه‌ای پیدا نشد" />
        ) : (
          <>
            <div className="table-scroll">
              <table>
                <caption className="sr-only">برنامه‌های تمام ناشران</caption>
                <thead>
                  <tr>
                    <th>برنامه</th>
                    <th>ناشر</th>
                    <th>پلتفرم</th>
                    <th>وضعیت</th>
                    <th>آخرین ویرایش</th>
                  </tr>
                </thead>
                <tbody>
                  {q.data.items.map((a) => (
                    <tr key={a.id}>
                      <td>
                        <Link href={`/admin/apps/${a.id}`}>
                          <strong>{a.title}</strong>
                        </Link>
                        <small className="admin-block" dir="ltr">
                          {a.identity}
                        </small>
                      </td>
                      <td>{a.publisherName}</td>
                      <td>
                        <bdi>{a.platform}</bdi>
                      </td>
                      <td>
                        <span className={`badge ${a.state}`}>
                          {stateLabels[a.state as keyof typeof stateLabels] ??
                            a.state}
                        </span>
                      </td>
                      <td>{date(a.updatedAt)}</td>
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
