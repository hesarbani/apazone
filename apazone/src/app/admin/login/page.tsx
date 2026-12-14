"use client";
import Link from "next/link";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import QRCode from "qrcode";
import { ShieldCheck } from "lucide-react";
import { adminApi, adminMutate, type AdminSession } from "@/lib/admin-api";
export default function Login() {
  const router = useRouter();
  const cache = useQueryClient();
  const [phase, setPhase] = useState<
    "password" | "factor" | "enroll" | "recovery"
  >("password");
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [recovery, setRecovery] = useState("");
  const [setup, setSetup] = useState<{ key: string; uri: string } | null>(null);
  const [email, setEmail] = useState("");
  const [qr, setQr] = useState("");
  const [codes, setCodes] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  useEffect(() => {
    let active = true;
    void adminApi<AdminSession>("/auth/session")
      .then((s) => {
        if (active && s.authenticated) router.replace("/admin");
        else if (active && s.enrollment) setPhase("enroll");
      })
      .catch(() => {});
    return () => {
      active = false;
    };
  }, [router]);
  useEffect(() => {
    let active = true;
    if (setup)
      void QRCode.toDataURL(setup.uri, {
        width: 220,
        margin: 2,
        errorCorrectionLevel: "M",
      })
        .then((url) => {
          if (active) setQr(url);
        })
        .catch(() => {
          if (active)
            setError("نمایش QR ناموفق بود؛ از کلید دستی استفاده کنید.");
        });
    return () => {
      active = false;
    };
  }, [setup]);
  const enter = () => {
    setPassword("");
    setCode("");
    setRecovery("");
    setSetup(null);
    setQr("");
    cache.removeQueries({ predicate: (q) => q.queryKey[0] === "admin" });
    router.replace("/admin");
  };
  return (
    <main id="main" className="auth-page admin-root">
      <Link className="brand" href="/">
        APAZONE <span>Admin</span>
      </Link>
      <section className="panel auth-card admin-login">
        <div className="admin-login-mark">
          <ShieldCheck size={28} />
        </div>
        <div className="eyebrow">ورود مستقل مدیریت کل</div>
        <h1>
          {phase === "enroll"
            ? "راه‌اندازی تأیید دومرحله‌ای"
            : phase === "recovery"
              ? "کدهای بازیابی شما"
              : "ورود امن مدیریت"}
        </h1>
        {phase === "password" || phase === "factor" ? (
          <>
            <p>این بخش مخصوص مدیران مجاز آپازون است.</p>
            <form
              onSubmit={async (e) => {
                e.preventDefault();
                setBusy(true);
                setError("");
                try {
                  const result = await adminMutate<{ status: string }>(
                    "/auth/login",
                    "POST",
                    {
                      username,
                      password,
                      code: code || null,
                      recoveryCode: recovery || null,
                    },
                  );
                  if (result.status === "authenticated") enter();
                  else if (result.status === "enrollment_required") {
                    setPassword("");
                    setPhase("enroll");
                  } else setPhase("factor");
                } catch (e) {
                  setError((e as Error).message);
                } finally {
                  setBusy(false);
                }
              }}
            >
              <label>
                نام کاربری
                <input
                  dir="ltr"
                  autoComplete="username"
                  maxLength={254}
                  required
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                />
              </label>
              <label>
                رمز عبور
                <input
                  type="password"
                  dir="ltr"
                  autoComplete="current-password"
                  maxLength={128}
                  required
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                />
              </label>
              {phase === "factor" && (
                <>
                  <label>
                    کد برنامه احراز هویت
                    <input
                      dir="ltr"
                      inputMode="numeric"
                      autoComplete="one-time-code"
                      pattern="[0-9]{6}"
                      maxLength={6}
                      value={code}
                      onChange={(e) => setCode(e.target.value)}
                    />
                  </label>
                  <label>
                    یا کد بازیابی
                    <input
                      dir="ltr"
                      autoComplete="off"
                      maxLength={100}
                      value={recovery}
                      onChange={(e) => setRecovery(e.target.value)}
                    />
                  </label>
                </>
              )}
              <button disabled={busy}>
                {busy
                  ? "در حال بررسی…"
                  : phase === "factor"
                    ? "تأیید و ورود"
                    : "ادامه ورود"}
              </button>
            </form>
          </>
        ) : phase === "enroll" ? (
          <>
            <p>
              برای اولین ورود، حساب را به برنامه احراز هویت متصل کنید. نشست
              راه‌اندازی پنج دقیقه اعتبار دارد.
            </p>
            {!setup ? (
              <>
                <label>
                  ایمیل حساب (برای حساب فاقد ایمیل)
                  <input
                    type="email"
                    dir="ltr"
                    autoComplete="email"
                    maxLength={254}
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                  />
                </label>
                <button
                  className="admin-wide"
                  disabled={busy}
                  onClick={async () => {
                    setBusy(true);
                    setError("");
                    try {
                      setSetup(
                        await adminMutate("/auth/mfa/setup", "POST", {
                          email: email || null,
                        }),
                      );
                    } catch (e) {
                      setError((e as Error).message);
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  نمایش QR و کلید راه‌اندازی
                </button>
              </>
            ) : (
              <>
                {qr && (
                  <div className="qr-box">
                    {/* QR is generated locally; no external service receives the secret. */}
                    <img
                      src={qr}
                      width={220}
                      height={220}
                      alt="کد QR اتصال حساب مدیریت به برنامه احراز هویت"
                    />
                  </div>
                )}
                <p className="muted">یا این کلید را به‌صورت دستی وارد کنید:</p>
                <bdi className="secret-key">{setup.key}</bdi>
                <form
                  onSubmit={async (e) => {
                    e.preventDefault();
                    setBusy(true);
                    setError("");
                    try {
                      const result = await adminMutate<{ codes: string[] }>(
                        "/auth/mfa/confirm",
                        "POST",
                        { code },
                      );
                      setSetup(null);
                      setQr("");
                      setCode("");
                      setCodes(result.codes);
                      setPhase("recovery");
                    } catch (e) {
                      setError((e as Error).message);
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  <label>
                    کد شش‌رقمی
                    <input
                      dir="ltr"
                      inputMode="numeric"
                      autoComplete="one-time-code"
                      required
                      pattern="[0-9]{6}"
                      maxLength={6}
                      value={code}
                      onChange={(e) => setCode(e.target.value)}
                    />
                  </label>
                  <button disabled={busy}>
                    {busy ? "در حال تأیید…" : "فعال‌سازی ورود دومرحله‌ای"}
                  </button>
                </form>
              </>
            )}
          </>
        ) : (
          <>
            <p>
              این کدها فقط اکنون نمایش داده می‌شوند. هر کد یک بار قابل استفاده
              است؛ آن‌ها را در محل امنی نگه دارید.
            </p>
            <div className="recovery-codes" aria-label="کدهای بازیابی">
              {codes.map((c) => (
                <bdi key={c}>{c}</bdi>
              ))}
            </div>
            <button
              className="secondary admin-wide"
              onClick={async () => {
                try {
                  await navigator.clipboard.writeText(codes.join("\n"));
                  setError("");
                } catch {
                  setError("کپی خودکار ممکن نیست؛ کدها را دستی ذخیره کنید.");
                }
              }}
            >
              کپی کدهای بازیابی
            </button>
            <button
              className="admin-wide"
              onClick={() => {
                setCodes([]);
                enter();
              }}
            >
              کدها را ذخیره کردم؛ ورود به مدیریت
            </button>
          </>
        )}
        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}
        <p className="admin-auth-note">
          نشست مدیریت از نشست فروشگاه و استودیو جداست.
        </p>
      </section>
      <Link href="/">بازگشت به فروشگاه</Link>
    </main>
  );
}
