"use client";
export default function ErrorPage({ reset }: { reset: () => void }) {
  return (
    <main id="main" className="auth-page">
      <h1>دریافت صفحه ناموفق بود</h1>
      <p>ارتباط را بررسی کنید و دوباره تلاش کنید.</p>
      <button onClick={reset}>تلاش دوباره</button>
    </main>
  );
}
