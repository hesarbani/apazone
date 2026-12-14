"use client";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { adminApi, date, type AdminPublisher } from "@/lib/admin-api";
import { faNumber, type Page } from "@/lib/api";
import { Empty, Failure, Loading } from "@/components/feedback";
import { AdminSearch, AdminPagination } from "@/components/admin/list-controls";
export default function Publishers() {
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const q = useQuery({
    queryKey: ["admin", "publishers", search, page],
    queryFn: () =>
      adminApi<Page<AdminPublisher>>(
        `/publishers?search=${encodeURIComponent(search)}&page=${page}`,
      ),
  });
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">فضاهای کاری ثبت‌شده</div>
          <h1>ناشران</h1>
          <p>فهرست ناشران و تعداد واقعی اعضا و برنامه‌های هر فضا.</p>
        </div>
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
          <Empty title="ناشری پیدا نشد" />
        ) : (
          <>
            <div className="table-scroll">
              <table>
                <caption className="sr-only">ناشران سیستم</caption>
                <thead>
                  <tr>
                    <th>نام ناشر</th>
                    <th>اعضا</th>
                    <th>برنامه‌ها</th>
                    <th>زمان ایجاد</th>
                    <th>شناسه</th>
                  </tr>
                </thead>
                <tbody>
                  {q.data.items.map((p) => (
                    <tr key={p.id}>
                      <td>
                        <strong>{p.name}</strong>
                      </td>
                      <td>{faNumber(p.members)}</td>
                      <td>{faNumber(p.apps)}</td>
                      <td>{date(p.createdAt)}</td>
                      <td>
                        <bdi>{p.id}</bdi>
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
