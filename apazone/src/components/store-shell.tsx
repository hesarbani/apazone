import Link from "next/link";
export function StoreShell({ children }: { children: React.ReactNode }) {
  return (
    <>
      <header className="store-header">
        <Link className="brand" href="/">
          <span className="brand-mark">ا</span> آپازون
        </Link>
        <nav aria-label="ناوبری فروشگاه">
          <Link href="/#catalog">برنامه‌ها</Link>
          <Link href="/console">پنل توسعه‌دهندگان</Link>
          <Link className="secondary" href="/login">
            ورود / ثبت‌نام
          </Link>
        </nav>
      </header>
      <main id="main" className="store-main store-detail">
        {children}
      </main>
      <footer className="store-footer">آپازون · کشف و دریافت برنامه‌ها</footer>
    </>
  );
}
