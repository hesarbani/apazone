import Link from "next/link";
import type { Metadata } from "next";
import { ArrowRight, Download, FileCheck2 } from "lucide-react";
import { getStoreApp, fileSize } from "@/lib/store-server";
import { StoreShell } from "@/components/store-shell";
export const metadata: Metadata = {
  title: "دریافت فایل",
  robots: { index: false, follow: true },
};
export default async function DownloadPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  const { app, release } = await getStoreApp(id);
  return (
    <StoreShell>
      <Link className="back-link" href={`/apps/${id}`}>
        <ArrowRight size={17} /> بازگشت به مشخصات برنامه
      </Link>
      <section className="panel download-card">
        <div className="admin-login-mark">
          <Download size={28} />
        </div>
        <div className="eyebrow">دانلود آزاد · بدون نیاز به حساب</div>
        <h1>{app.title}</h1>
        <p>
          نسخه <bdi>{release.versionName}</bdi> · {fileSize(release.sizeBytes)}
        </p>
        {release.isDemo ? (
          <p className="demo-notice">
            این دانلود، تصویر PNG نمونه است؛ فایل نصب نرم‌افزار نیست.
          </p>
        ) : (
          <p>
            {release.hostedLocally ? (
              "فایل از فضای دانلود آپازون دریافت می‌شود."
            ) : (
              <>
                با انتخاب دانلود، دریافت فایل از منبع بیرونی{" "}
                <bdi>{release.downloadHost}</bdi> آغاز می‌شود. در دسترس بودن آن
                به سرور منبع بستگی دارد.
              </>
            )}
          </p>
        )}
        <a
          className="button download-main"
          href={`/api/v1/catalog/${id}/download`}
        >
          <Download size={20} />
          {release.isDemo ? "دریافت فایل PNG تستی" : "دریافت فایل"}
        </a>
        <p className="muted">
          نام فایل: <bdi>{release.fileName}</bdi>
        </p>
        <div className="checksum">
          <h2>
            <FileCheck2 size={18} /> شناسه صحت فایل SHA-256
          </h2>
          <code dir="ltr">{release.sha256}</code>
          <p>
            این شناسه برای تطبیق فایل دریافتی است؛ به‌تنهایی تضمین امنیت فایل
            نیست.
          </p>
        </div>
        <p className="muted">
          منبع: {release.sourceName} · مجوز: <bdi>{release.license}</bdi>
        </p>
      </section>
    </StoreShell>
  );
}
