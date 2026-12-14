import "server-only";
import { cache } from "react";
import { notFound } from "next/navigation";
import type { components } from "./generated/api";
export type StoreDetail =
  components["schemas"]["Apazone.Application.Distribution.StoreDetailDto"];
export const getStoreApp = cache(async (id: string): Promise<StoreDetail> => {
  if (
    !/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/i.test(id)
  )
    notFound();
  const origin = process.env.API_ORIGIN ?? "http://127.0.0.1:5205";
  const response = await fetch(
    `${origin}/api/v1/catalog/${encodeURIComponent(id)}`,
    { cache: "no-store" },
  );
  if (response.status === 404) notFound();
  if (!response.ok)
    throw new Error("دریافت برنامه موقتاً ممکن نیست؛ دوباره تلاش کنید.");
  return response.json();
});
export const fileSize = (bytes: number) =>
  new Intl.NumberFormat("fa-IR", { maximumFractionDigits: 1 }).format(
    bytes / 1024 / 1024,
  ) + " مگابایت";
