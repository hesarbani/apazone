"use client";
import Link from "next/link";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Upload, ArrowRight, ExternalLink } from "lucide-react";
import type { components } from "@/lib/generated/api";
import { ApiError } from "@/lib/api";
import { adminApi, adminMutate, type AdminSession } from "@/lib/admin-api";
import { Failure, Loading } from "@/components/feedback";
import { useAdmin, Denied } from "./shell";
import { AdminDialog } from "./dialog";
type Detail =
  components["schemas"]["Apazone.Application.Distribution.StoreDetailDto"];
type Artifact =
  components["schemas"]["Apazone.Application.Distribution.ArtifactDto"];
const initial = {
  platform: "Android",
  identity: "",
  title: "",
  summary: "",
  description: "",
  category: "ابزار",
  versionName: "1.0.0",
  downloadUrl: "",
  sourceName: "بارگذاری ادمین",
  sourcePage: "",
  originalDeveloper: "",
  license: "",
  sha256: "",
  sizeBytes: "",
  reason: "",
};
export function StoreEditor({
  id,
  storeOrigin,
}: {
  id?: string;
  storeOrigin: string;
}) {
  const { session, reauth } = useAdmin();
  const router = useRouter();
  const cache = useQueryClient();
  const [fields, setFields] = useState(initial);
  const [mode, setMode] = useState("upload");
  const [file, setFile] = useState<File | null>(null);
  const [demo, setDemo] = useState(false);
  const [artifact, setArtifact] = useState<Artifact | null>(null);
  const [artifactId, setArtifactId] = useState<string | undefined>();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [confirm, setConfirm] = useState(false);
  const [key, setKey] = useState("");
  const [notice, setNotice] = useState("");
  const query = useQuery({
    queryKey: ["admin", "store", id],
    queryFn: () => adminApi<Detail>(`/store/apps/${id}`),
    enabled: !!id,
  });
  useEffect(() => {
    setKey(crypto.randomUUID());
  }, []);
  useEffect(() => {
    if (query.data) {
      const d = query.data;
      setFields({
        platform: d.app.platform,
        identity: d.app.identity,
        title: d.app.title,
        summary: d.app.summary,
        description: d.app.description,
        category: d.app.category,
        versionName: d.release.versionName || "1.0.0",
        downloadUrl: d.downloadUrl ?? "",
        sourceName: d.release.sourceName || "بارگذاری ادمین",
        sourcePage: d.release.sourcePage,
        originalDeveloper: d.release.originalDeveloper,
        license: d.release.license,
        sha256: d.release.sha256,
        sizeBytes: d.release.sizeBytes ? String(d.release.sizeBytes) : "",
        reason: "",
      });
      setArtifactId(d.artifactId ?? undefined);
      setMode(
        d.artifactId ||
          !d.release.id ||
          d.release.id === "00000000-0000-0000-0000-000000000000"
          ? "upload"
          : "external",
      );
      setDemo(d.release.isDemo);
    }
  }, [query.data]);
  if (!session.permissions.includes("apps:write")) return <Denied />;
  if (id && query.isPending) return <Loading />;
  if (id && query.error)
    return <Failure error={query.error} retry={() => void query.refetch()} />;
  const field = (
    name: keyof typeof initial,
    label: string,
    options: {
      type?: string;
      required?: boolean;
      max?: number;
      dir?: "ltr" | "rtl";
    } = {},
  ) => (
    <label>
      {label}
      <input
        name={name}
        type={options.type ?? "text"}
        value={fields[name]}
        onChange={(e) => setFields((f) => ({ ...f, [name]: e.target.value }))}
        required={options.required ?? true}
        maxLength={options.max ?? 200}
        dir={options.dir}
        disabled={busy || (!!id && name === "identity")}
      />
    </label>
  );
  const failed = (e: unknown) => {
    setError((e as Error).message);
    if (e instanceof ApiError && e.status === 428) reauth();
  };
  return (
    <>
      <Link className="back-link" href="/admin/apps">
        <ArrowRight size={17} /> مدیریت برنامه‌ها
      </Link>
      <div className="page-heading">
        <div>
          <div className="eyebrow">ورود محتوا توسط ادمین</div>
          <h1>
            {id ? "انتشار نسخه و مدیریت برنامه" : "افزودن برنامه به فروشگاه"}
          </h1>
          <p>
            منبع و مجوز را بررسی کنید؛ انتشار، برنامه را برای کاربران ناشناس
            قابل مشاهده می‌کند.
          </p>
        </div>
      </div>
      {notice && (
        <p className="success" role="status">
          {notice}
        </p>
      )}
      <form
        className="panel admin-form store-editor"
        onSubmit={async (e) => {
          e.preventDefault();
          if (mode === "upload" && !artifactId) {
            setError("ابتدا فایل را بارگذاری کنید.");
            return;
          }
          setBusy(true);
          setError("");
          try {
            const result = await adminMutate<Detail>(
              id ? `/store/apps/${id}` : "/store/apps",
              id ? "PUT" : "POST",
              {
                input: {
                  ...fields,
                  sizeBytes: Number(fields.sizeBytes) || 0,
                  artifactId: mode === "upload" ? artifactId : null,
                },
              },
              id ? query.data?.app.version : undefined,
              key,
            );
            setKey(crypto.randomUUID());
            setNotice("نسخه منتشر شد و صفحه عمومی در دسترس است.");
            await cache.invalidateQueries({ queryKey: ["admin", "apps"] });
            await cache.invalidateQueries({ queryKey: ["admin", "dashboard"] });
            await cache.invalidateQueries({ queryKey: ["catalog"] });
            if (!id) router.replace(`/admin/apps/${result.app.id}`);
            else await query.refetch();
          } catch (e) {
            failed(e);
          } finally {
            setBusy(false);
          }
        }}
      >
        <h2>مشخصات برنامه</h2>
        <div className="form-grid">
          {field("title", "عنوان", { max: 100 })}
          {field("identity", "شناسه یکتا مانند ir.apazone.example", {
            max: 200,
            dir: "ltr",
          })}
          <label>
            پلتفرم
            <select
              value={fields.platform}
              disabled={!!id || busy}
              onChange={(e) =>
                setFields((f) => ({ ...f, platform: e.target.value }))
              }
            >
              <option value="Android">اندروید</option>
              <option value="Windows">ویندوز</option>
            </select>
          </label>
          {field("category", "دسته‌بندی", { max: 80 })}
          {field("versionName", "نسخه", { max: 80, dir: "ltr" })}
          {field("originalDeveloper", "سازنده / صاحب فایل", { max: 120 })}
          {field("license", "مجوز توزیع", { max: 100 })}
          {field("sourceName", "نام منبع", { max: 100 })}
        </div>
        {field("summary", "خلاصه", { max: 160 })}
        <label>
          توضیحات
          <textarea
            value={fields.description}
            onChange={(e) =>
              setFields((f) => ({ ...f, description: e.target.value }))
            }
            maxLength={10000}
            rows={5}
          />
        </label>
        <h2>فایل و منبع دانلود</h2>
        <label>
          روش دریافت
          <select
            value={mode}
            disabled={busy}
            onChange={(e) => setMode(e.target.value)}
          >
            <option value="upload">بارگذاری فایل از دستگاه</option>
            <option value="external">لینک مستقیم از منبع بیرونی</option>
          </select>
        </label>
        {mode === "upload" ? (
          <div className="upload-box">
            <label>
              فایل (حداکثر ۶۴ مگابایت)
              <input
                key={String(demo)}
                type="file"
                accept={demo ? ".png" : ".apk,.exe,.msi,.msix,.zip"}
                disabled={busy}
                onChange={(e) => {
                  setFile(e.target.files?.[0] ?? null);
                  setArtifact(null);
                  setArtifactId(undefined);
                }}
              />
            </label>
            <label className="admin-check">
              <input
                type="checkbox"
                checked={demo}
                disabled={busy}
                onChange={(e) => {
                  setDemo(e.target.checked);
                  setArtifact(null);
                  setArtifactId(undefined);
                  setFile(null);
                }}
              />
              نمونهٔ تستی PNG؛ فقط در محیط توسعه
            </label>
            <p className="muted">
              فایل نصب واقعی به اسکن موفق ClamAV نیاز دارد. تصویر نمونه به‌عنوان
              برنامهٔ نصب‌شدنی منتشر نمی‌شود.
            </p>
            <button
              className="secondary"
              type="button"
              disabled={busy || !file}
              onClick={async () => {
                if (!file) return;
                if (file.size > 64 * 1024 * 1024) {
                  setError("حداکثر حجم ۶۴ مگابایت است.");
                  return;
                }
                setBusy(true);
                setError("");
                try {
                  const s = await adminApi<AdminSession>("/auth/session");
                  const body = new FormData();
                  body.set("file", file);
                  body.set("demo", String(demo));
                  const response = await fetch(
                    "/api/v1/admin/store/artifacts",
                    {
                      method: "POST",
                      credentials: "same-origin",
                      headers: { "X-CSRF-TOKEN": s.csrfToken },
                      body,
                    },
                  );
                  const result = await response
                    .json()
                    .catch(() => ({
                      message:
                        "بارگذاری فایل ناموفق بود؛ محدودیت حجم و اتصال سرور را بررسی کنید.",
                    }));
                  if (!response.ok)
                    throw new ApiError(
                      response.status,
                      result.message ?? "آپلود فایل ناموفق بود.",
                    );
                  setArtifact(result);
                  setArtifactId(result.id);
                  setFields((f) => ({
                    ...f,
                    sha256: result.sha256,
                    sizeBytes: String(result.sizeBytes),
                  }));
                } catch (e) {
                  failed(e);
                } finally {
                  setBusy(false);
                }
              }}
            >
              <Upload size={17} />
              بارگذاری فایل
            </button>
            {artifact ? (
              <p className="success" role="status">
                فایل آماده است: <bdi>{artifact.fileName}</bdi> ·{" "}
                {artifact.isDemo ? "نمونه PNG" : "اسکن موفق"}
              </p>
            ) : artifactId ? (
              <p className="muted">
                فایل نسخه قبلی انتخاب شده است؛ برای جایگزینی، فایل جدید بارگذاری
                کنید.
              </p>
            ) : null}
          </div>
        ) : (
          <>
            <p className="muted">
              فقط لینک HTTPS از دامنه‌های تأییدشدهٔ سرور پذیرفته می‌شود. سرور
              لینک را واکشی یا به‌صورت خودکار اسکن نمی‌کند.
            </p>
            {field("downloadUrl", "لینک مستقیم فایل", {
              type: "url",
              dir: "ltr",
              max: 2048,
            })}
            <div className="form-grid">
              {field("sha256", "SHA-256 اعلام‌شده در منبع", {
                dir: "ltr",
                max: 64,
              })}
              {field("sizeBytes", "حجم فایل به بایت", {
                type: "number",
                dir: "ltr",
              })}
            </div>
          </>
        )}
        {field("sourcePage", "صفحه منبع / مجوز", {
          type: "url",
          dir: "ltr",
          max: 2048,
          required: mode === "external",
        })}
        <label>
          دلیل و نتیجه بررسی محتوا و حق توزیع
          <textarea
            minLength={5}
            maxLength={1000}
            value={fields.reason}
            onChange={(e) =>
              setFields((f) => ({ ...f, reason: e.target.value }))
            }
            required
            rows={3}
          />
        </label>
        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}
        <div className="admin-form-actions">
          <button disabled={busy || !key}>
            {busy ? "در حال انجام…" : "انتشار در فروشگاه عمومی"}
          </button>
          {id && query.data?.app.state === "Published" && (
            <>
              <Link
                className="secondary"
                href={`${storeOrigin}/apps/${id}`}
                target="_blank"
              >
                مشاهده صفحه عمومی <ExternalLink size={16} />
              </Link>
              <button
                className="secondary danger"
                type="button"
                onClick={() => {
                  setError("");
                  setConfirm(true);
                }}
              >
                لغو انتشار
              </button>
            </>
          )}
        </div>
      </form>
      {confirm && id && (
        <AdminDialog
          title="لغو انتشار برنامه"
          busy={busy}
          onClose={() => setConfirm(false)}
        >
          <p>
            برنامه از فهرست عمومی و مسیر دانلود خارج می‌شود. فایل و تاریخچه حذف
            نمی‌شوند.
          </p>
          <form
            className="admin-form"
            onSubmit={async (e) => {
              e.preventDefault();
              const f = new FormData(e.currentTarget);
              setBusy(true);
              setError("");
              try {
                await adminMutate(
                  `/store/apps/${id}/revoke`,
                  "POST",
                  { reason: f.get("reason") },
                  query.data?.app.version,
                  crypto.randomUUID(),
                );
                setConfirm(false);
                setNotice("انتشار لغو شد؛ دانلود عمومی بسته است.");
                await query.refetch();
                await cache.invalidateQueries({ queryKey: ["admin", "apps"] });
                await cache.invalidateQueries({ queryKey: ["catalog"] });
              } catch (e) {
                failed(e);
              } finally {
                setBusy(false);
              }
            }}
          >
            <label>
              دلیل لغو
              <textarea name="reason" minLength={5} maxLength={1000} required />
            </label>
            {error && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            <button disabled={busy}>تأیید لغو انتشار</button>
          </form>
        </AdminDialog>
      )}
    </>
  );
}
