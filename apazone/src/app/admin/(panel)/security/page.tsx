"use client";
import { useState } from "react";
import { KeyRound, ShieldCheck } from "lucide-react";
import { adminMutate } from "@/lib/admin-api";
import { ApiError } from "@/lib/api";
import { useAdmin } from "@/components/admin/shell";
import { AdminDialog } from "@/components/admin/dialog";
export default function Security() {
  const { reauth } = useAdmin();
  const [confirm, setConfirm] = useState(false);
  const [codes, setCodes] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  return (
    <>
      <div className="page-heading">
        <div>
          <div className="eyebrow">حفاظت از دسترسی مدیریتی</div>
          <h1>امنیت حساب</h1>
          <p>
            ورود دومرحله‌ای اجباری است و نشست مدیریت پس از بیست دقیقه منقضی
            می‌شود.
          </p>
        </div>
        <ShieldCheck size={30} />
      </div>
      <div className="admin-summary-grid">
        <section className="panel admin-summary">
          <h2>عملیات حساس</h2>
          <p>
            تأیید هویت برای تغییرات حساس پنج دقیقه اعتبار دارد. برای ادامه، رمز
            و یک کد تازه وارد کنید.
          </p>
          <button className="secondary" onClick={reauth}>
            <ShieldCheck size={18} /> تأیید مجدد هویت
          </button>
        </section>
        <section className="panel admin-summary">
          <h2>کدهای بازیابی</h2>
          <p>
            در صورت از دست دادن برنامه احراز هویت، همراه رمز عبور از یک کد
            بازیابی استفاده کنید. هر کد فقط یک بار معتبر است.
          </p>
          <button
            className="secondary"
            onClick={() => {
              setError("");
              setConfirm(true);
            }}
          >
            <KeyRound size={18} /> تولید کدهای تازه
          </button>
        </section>
      </div>
      {codes.length > 0 && (
        <section className="panel admin-summary admin-recovery-panel">
          <h2>کدهای تازه — فقط همین بار نمایش داده می‌شوند</h2>
          <div className="recovery-codes">
            {codes.map((c) => (
              <bdi key={c}>{c}</bdi>
            ))}
          </div>
          <button
            className="secondary"
            onClick={async () => {
              try {
                await navigator.clipboard.writeText(codes.join("\n"));
              } catch {
                setError("کپی ممکن نیست؛ کدها را دستی ذخیره کنید.");
              }
            }}
          >
            کپی کدها
          </button>
          <button className="text-button" onClick={() => setCodes([])}>
            ذخیره کردم؛ پنهان کن
          </button>
        </section>
      )}
      {error && !confirm && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {confirm && (
        <AdminDialog
          title="جایگزینی کدهای بازیابی"
          busy={busy}
          onClose={() => setConfirm(false)}
        >
          <p>
            همه کدهای بازیابی قبلی نامعتبر می‌شوند. کدهای تازه را در محل امنی
            نگه دارید.
          </p>
          {error && (
            <p className="error" role="alert">
              {error}
            </p>
          )}
          <div className="admin-form-actions">
            <button
              disabled={busy}
              onClick={async () => {
                setBusy(true);
                setError("");
                try {
                  const result = await adminMutate<{ codes: string[] }>(
                    "/auth/recovery-codes",
                    "POST",
                    {},
                  );
                  setCodes(result.codes);
                  setConfirm(false);
                } catch (e) {
                  setError((e as Error).message);
                  if (e instanceof ApiError && e.status === 428) reauth();
                } finally {
                  setBusy(false);
                }
              }}
            >
              {busy ? "در حال ایجاد…" : "تولید و ابطال کدهای قبلی"}
            </button>
            <button
              className="secondary"
              disabled={busy}
              onClick={() => setConfirm(false)}
            >
              انصراف
            </button>
          </div>
        </AdminDialog>
      )}
    </>
  );
}
