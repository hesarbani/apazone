"use client";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { ArrowUpLeft, Boxes, Code2, Search, ShieldCheck } from "lucide-react";
import { api, type Page, type StoreApp } from "@/lib/api";
import { AdminPagination } from "@/components/admin/list-controls";
import { Empty, Failure, Loading } from "@/components/feedback";
export default function Store() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [draft, setDraft] = useState("");
  const catalog = useQuery({
    queryKey: ["catalog", search, page],
    queryFn: () =>
      api<Page<StoreApp>>(
        `/catalog?search=${encodeURIComponent(search)}&page=${page}&pageSize=12`,
      ),
  });
  return (
    <>
      <header className="store-header">
        <Link className="brand" href="/">
          <span className="brand-mark">ا</span> آپازون
        </Link>
        <nav aria-label="ناوبری اصلی">
          <Link href="#catalog">برنامه‌ها</Link>
          <Link href="/console">
            پنل توسعه‌دهندگان <Code2 size={18} />
          </Link>
          <Link className="secondary" href="/login">
            ورود / ثبت‌نام
          </Link>
        </nav>
      </header>
      <main id="main" className="store-main">
        <section className="hero">
          <div className="eyebrow">APAZONE · دنیای برنامه‌ها</div>
          <h1>
            برنامه‌های تازه،
            <br />
            <span>امکان‌های بیشتر.</span>
          </h1>
          <p>
            برنامه‌ها را کشف کنید؛ یا ساختهٔ خودتان را در آپازون به دست کاربران
            برسانید.
          </p>
          <div className="hero-actions">
            <a className="button" href="#catalog">
              کاوش برنامه‌ها <ArrowUpLeft size={18} />
            </a>
            <Link className="secondary" href="/console">
              توسعه‌دهنده هستم
            </Link>
          </div>
          <div className="hero-orbit" aria-hidden="true">
            <Boxes size={110} />
          </div>
        </section>
        <section id="catalog">
          <div className="section-heading">
            <div>
              <div className="eyebrow">کاتالوگ آپازون</div>
              <h2>برنامه‌های منتشرشده</h2>
            </div>
            <form
              className="search"
              onSubmit={(e) => {
                e.preventDefault();
                setSearch(draft);
                setPage(1);
              }}
            >
              <Search size={18} />
              <input
                aria-label="جست‌وجوی برنامه"
                placeholder="نام برنامه یا شناسه…"
                value={draft}
                maxLength={100}
                onChange={(e) => setDraft(e.target.value)}
              />
              <button type="submit" className="text-button">
                جست‌وجو
              </button>
            </form>
          </div>
          {catalog.isPending ? (
            <Loading />
          ) : catalog.error ? (
            <Failure
              error={catalog.error}
              retry={() => void catalog.refetch()}
            />
          ) : !catalog.data.items.length ? (
            <Empty
              title={
                search ? "برنامه‌ای پیدا نشد" : "هنوز برنامه‌ای منتشر نشده"
              }
            >
              <p>
                برنامه‌ها پس از بررسی و انتشار در این بخش نمایش داده می‌شوند.
              </p>
            </Empty>
          ) : (
            <div className="app-grid">
              {catalog.data.items.map((app) => (
                <article className="panel app-card" key={app.id}>
                  <div className="app-icon">
                    {app.isDemo ? (
                      <img
                        src="/demo/apazone-demo.png"
                        width={64}
                        height={64}
                        loading="lazy"
                        alt="تصویر نمونه تستی"
                      />
                    ) : (
                      <Boxes />
                    )}
                  </div>
                  <span className="tag">
                    {app.isDemo ? "PNG · نمونه تستی" : app.platform}
                  </span>
                  <h3>
                    <Link href={`/apps/${app.id}`}>{app.title}</Link>
                  </h3>
                  <p>{app.summary}</p>
                  <small>{app.category}</small>
                  <Link
                    className="secondary small-button"
                    href={`/apps/${app.id}`}
                  >
                    مشخصات و دانلود
                  </Link>
                </article>
              ))}
            </div>
          )}
          {catalog.data && catalog.data.total > catalog.data.pageSize && (
            <AdminPagination
              page={page}
              size={catalog.data.pageSize}
              total={catalog.data.total}
              onPage={setPage}
            />
          )}
        </section>
        <section className="publisher-banner">
          <ShieldCheck size={38} />
          <div>
            <h2>برای سازندگان ایده‌های تازه</h2>
            <p>برنامه و صفحهٔ فروشگاه خود را در استودیو آپازون مدیریت کنید.</p>
          </div>
          <Link className="button" href="/console">
            ورود به استودیو <ArrowUpLeft size={18} />
          </Link>
        </section>
      </main>
      <footer className="store-footer">
        آپازون · ساخته‌شده برای کشف و ساختن
      </footer>
    </>
  );
}
