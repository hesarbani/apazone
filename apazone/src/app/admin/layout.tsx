import { connection } from "next/server";
import type { Metadata } from "next";
export const metadata: Metadata = {
  title: "مدیریت کل آپازون",
  robots: { index: false, follow: false },
};
export default async function Layout({
  children,
}: {
  children: React.ReactNode;
}) {
  await connection();
  return children;
}
