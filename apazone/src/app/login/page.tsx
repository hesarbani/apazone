"use client";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { mutate } from "@/lib/api";
export default function Login() {
  const router = useRouter();
  const cache = useQueryClient();
  const [mode, setMode] = useState<"login" | "register">("login");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  return (
    <main id="main" className="auth-page">
      <Link className="brand" href="/">
        APAZONE <span>Studio</span>
      </Link>
      <section className="panel auth-card">
        <div className="eyebrow">به استودیو آپازون خوش آمدید</div>
        <h1>{mode === "login" ? "ورود به حساب" : "ساخت حساب"}</h1>
        <p>مدیریت برنامه‌ها از یک فضای مشترک و امن.</p>
        <form
          onSubmit={async (e) => {
            e.preventDefault();
            const data = new FormData(e.currentTarget);
            setBusy(true);
            setError("");
            setNotice("");
            try {
              await mutate(`/auth/${mode}`, "POST", {
                email: data.get("email"),
                password: data.get("password"),
              });
              if (mode === "register") {
                setMode("login");
                setNotice("حساب ساخته شد؛ اکنون وارد شوید.");
              } else {
                cache.clear();
                router.push("/console");
              }
            } catch (e) {
              setError(e instanceof Error ? e.message : "ارتباط برقرار نشد.");
            } finally {
              setBusy(false);
            }
          }}
        >
          <label>
            {mode === "register" ? "ایمیل" : "ایمیل یا نام کاربری"}
            <input
              type={mode === "register" ? "email" : "text"}
              name="email"
              dir="ltr"
              autoComplete="username"
              required
              maxLength={254}
            />
          </label>
          <label>
            رمز عبور
            <input
              type="password"
              name="password"
              dir="ltr"
              required
              minLength={mode === "register" ? 12 : 1}
              maxLength={128}
              autoComplete={
                mode === "register" ? "new-password" : "current-password"
              }
            />
          </label>
          {mode === "register" && (
            <small>حداقل ۱۲ نویسه، شامل حروف بزرگ و کوچک، عدد و نشانه.</small>
          )}
          {error && (
            <p className="error" role="alert">
              {error}
            </p>
          )}
          {notice && (
            <p className="success" role="status">
              {notice}
            </p>
          )}
          <button disabled={busy}>
            {busy
              ? "در حال انجام…"
              : mode === "login"
                ? "ورود به استودیو"
                : "ساخت حساب"}
          </button>
        </form>
        <button
          className="text-button"
          onClick={() => {
            setMode(mode === "login" ? "register" : "login");
            setError("");
            setNotice("");
          }}
        >
          {mode === "login"
            ? "حساب ندارید؟ ثبت‌نام کنید"
            : "قبلاً ثبت‌نام کرده‌اید؟ وارد شوید"}
        </button>
      </section>
      <Link href="/admin/login">ورود به مدیریت کل سیستم</Link>
      <Link href="/">بازگشت به فروشگاه</Link>
    </main>
  );
}
