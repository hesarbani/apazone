import type { Metadata } from "next";
import localFont from "next/font/local";
import { Providers } from "@/components/providers";
import "./globals.css";
const vazirmatn = localFont({
  src: "./fonts/Vazirmatn-Variable.woff2",
  variable: "--font-vazirmatn",
  weight: "100 900",
  style: "normal",
  display: "swap",
  fallback: ["Tahoma", "Arial", "sans-serif"],
});
export const metadata: Metadata = {
  title: { default: "آپازون | دنیای برنامه‌ها", template: "%s | آپازون" },
  description: "فروشگاه برنامه و پنل توسعه‌دهندگان آپازون",
};
export default function RootLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <html lang="fa" dir="rtl" className={vazirmatn.variable}>
      <body>
        <a className="skip-link" href="#main">
          رفتن به محتوا
        </a>
        <Providers>{children}</Providers>
      </body>
    </html>
  );
}
