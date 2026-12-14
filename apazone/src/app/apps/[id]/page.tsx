import Link from "next/link";
import type { Metadata } from "next";
import { ArrowRight, Boxes, Download, ExternalLink } from "lucide-react";
import { getStoreApp, fileSize } from "@/lib/store-server";
import { StoreShell } from "@/components/store-shell";
type Props = { params: Promise<{ id: string }> };
export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const detail = await getStoreApp((await params).id);
  return { title: detail.app.title, description: detail.app.summary };
}
export default async function AppPage({ params }: Props) {
  const { id } = await params;
  const { app, release, publisher } = await getStoreApp(id);
  return (
    <StoreShell>
      <Link className="back-link" href="/#catalog">
        <ArrowRight size={17} /> همه برنامه‌ها
      </Link>
      <section className="panel app-detail-hero">
        <div className="detail-art">
          {release.isDemo ? (
            <img
              src="/demo/apazone-demo.png"
              width={180}
              height={180}
              alt="تصویر نمونهٔ تستی آپازون"
            />
          ) : (
            <Boxes size={80} />
          )}
        </div>
        <div>
          <div className="eyebrow">
            {app.category} · {release.isDemo ? "نمونهٔ تستی" : app.platform}
          </div>
          <h1>{app.title}</h1>
          <p>{app.summary}</p>
          <p className="muted">
            سازنده: {release.originalDeveloper} · گردآوری: {publisher}
          </p>
          <Link className="button" href={`/apps/${id}/download`}>
            <Download size={18} />
            {release.isDemo ? "دانلود تصویر تستی" : "صفحه دانلود"}
          </Link>
          <small className="download-free">بدون نیاز به ورود یا ثبت‌نام</small>
        </div>
      </section>
      {release.isDemo && (
        <aside className="demo-notice" role="note">
          <strong>این مورد یک نمونهٔ تستی است.</strong> فایل دانلودی تصویر PNG
          است و برنامهٔ قابل نصب نیست. این نمونه برای آزمایش مسیر دانلود ساخته
          شده است.
        </aside>
      )}
      <div className="store-detail-grid">
        <section className="panel">
          <h2>درباره این برنامه</h2>
          <p className="app-description">{app.description || app.summary}</p>
        </section>
        <section className="panel">
          <h2>اطلاعات نسخه</h2>
          <dl className="release-facts">
            <div>
              <dt>نسخه</dt>
              <dd>
                <bdi>{release.versionName}</bdi>
              </dd>
            </div>
            <div>
              <dt>حجم</dt>
              <dd>{fileSize(release.sizeBytes)}</dd>
            </div>
            <div>
              <dt>نوع فایل</dt>
              <dd>{release.isDemo ? "PNG آزمایشی" : app.platform}</dd>
            </div>
            <div>
              <dt>منبع</dt>
              <dd>{release.sourceName}</dd>
            </div>
            <div>
              <dt>مجوز</dt>
              <dd>
                <bdi>{release.license}</bdi>
              </dd>
            </div>
          </dl>
          {release.sourcePage && (
            <a
              className="text-button"
              href={release.sourcePage}
              rel="noopener noreferrer"
              target="_blank"
            >
              مشاهده منبع اصلی <ExternalLink size={16} />
            </a>
          )}
        </section>
      </div>
    </StoreShell>
  );
}
