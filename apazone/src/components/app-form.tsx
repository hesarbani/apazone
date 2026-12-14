"use client";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { useState, useEffect } from "react";
import { ArrowRight, Save } from "lucide-react";
import { usePublisher } from "./console-shell";
import { mutate, publisherPath, type StoreApp } from "@/lib/api";
const categories = [
  "ابزارهای کاربردی",
  "بازی",
  "آموزشی",
  "بهره‌وری",
  "سرگرمی",
  "ارتباطات",
  "سایر",
];
export function AppForm({ app }: { app?: StoreApp }) {
  const publisher = usePublisher();
  const router = useRouter();
  const cache = useQueryClient();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [dirty, setDirty] = useState(false);
  useEffect(() => {
    const warn = (e: BeforeUnloadEvent) => {
      if (dirty) {
        e.preventDefault();
      }
    };
    window.addEventListener("beforeunload", warn);
    return () => window.removeEventListener("beforeunload", warn);
  }, [dirty]);
  return (
    <>
      <Link className="back-link" href="/console/apps">
        <ArrowRight size={17} /> برنامه‌ها
      </Link>
      <div className="page-heading">
        <div>
          <div className="eyebrow">اطلاعات صفحهٔ فروشگاه</div>
          <h1>{app ? "ویرایش برنامه" : "افزودن برنامهٔ جدید"}</h1>
          <p>اطلاعات به‌صورت پیش‌نویس ذخیره می‌شود.</p>
        </div>
      </div>
      <section className="panel form-panel">
        <form
          onChange={() => setDirty(true)}
          onSubmit={async (e) => {
            e.preventDefault();
            const f = new FormData(e.currentTarget);
            const body = {
              title: f.get("title"),
              summary: f.get("summary"),
              category: f.get("category"),
              ...(app
                ? { description: f.get("description") }
                : { platform: f.get("platform"), identity: f.get("identity") }),
            };
            setBusy(true);
            setError("");
            try {
              await mutate<StoreApp>(
                `${publisherPath(publisher.id)}/apps${app ? `/${app.id}` : ""}`,
                app ? "PATCH" : "POST",
                body,
                app?.version,
              );
              setDirty(false);
              await cache.invalidateQueries({
                queryKey: ["apps", publisher.id],
              });
              await cache.invalidateQueries({
                queryKey: ["dashboard", publisher.id],
              });
              if (app)
                await cache.invalidateQueries({
                  queryKey: ["app", publisher.id, app.id],
                });
              router.push("/console/apps");
            } catch (e) {
              setError((e as Error).message);
            } finally {
              setBusy(false);
            }
          }}
        >
          <div className="form-grid">
            <label>
              نام برنامه
              <input
                name="title"
                required
                minLength={2}
                maxLength={100}
                defaultValue={app?.title}
                placeholder="نامی که کاربران می‌بینند"
              />
            </label>
            <label>
              دسته‌بندی
              <select
                name="category"
                required
                defaultValue={app?.category ?? ""}
              >
                <option value="" disabled>
                  انتخاب دسته‌بندی
                </option>
                {categories.map((c) => (
                  <option key={c}>{c}</option>
                ))}
              </select>
            </label>
            <label>
              پلتفرم
              <select
                name="platform"
                defaultValue={app?.platform ?? "Android"}
                disabled={!!app}
              >
                <option value="Android">Android</option>
                <option value="Windows">Windows</option>
              </select>
            </label>
            <label>
              شناسهٔ برنامه
              <input
                name="identity"
                required
                maxLength={200}
                pattern="[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+"
                dir="ltr"
                readOnly={!!app}
                defaultValue={app?.identity}
                placeholder="ir.example.myapp"
              />
              <small>شناسه پس از ثبت قابل تغییر نیست.</small>
            </label>
            <label className="full-width">
              توضیح کوتاه
              <input
                name="summary"
                maxLength={160}
                defaultValue={app?.summary}
                placeholder="کاربرد اصلی برنامه در یک جمله"
              />
            </label>
            {app && (
              <label className="full-width">
                توضیحات کامل
                <textarea
                  name="description"
                  rows={8}
                  maxLength={10000}
                  defaultValue={app.description}
                />
              </label>
            )}
          </div>
          {error && (
            <div className="error" role="alert">
              {error}
            </div>
          )}
          <div className="form-footer">
            <p className="muted">این عملیات برنامه را منتشر نمی‌کند.</p>
            <button disabled={busy || (app && app.state !== "Draft")}>
              <Save size={18} />
              {busy ? "در حال ذخیره…" : "ذخیرهٔ پیش‌نویس"}
            </button>
          </div>
        </form>
      </section>
    </>
  );
}
