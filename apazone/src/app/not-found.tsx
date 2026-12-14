import Link from "next/link";
export default function NotFound() {
  return (
    <main id="main" className="auth-page">
      <h1>صفحه پیدا نشد</h1>
      <Link className="button" href="/">
        بازگشت به آپازون
      </Link>
    </main>
  );
}
