import type { components } from "./generated/api";
type Schema = components["schemas"];
export type Session =
  Schema["Apazone.Api.Controllers.AccountController.SessionDto"];
export type Publisher = Schema["Apazone.Application.Abstractions.PublisherDto"];
export type StoreApp = Schema["Apazone.Application.Abstractions.AppDto"];
export type Dashboard = Schema["Apazone.Application.Abstractions.DashboardDto"];
export type Page<T> = Omit<Schema["PageAppDto"], "items"> & { items: T[] };

export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
  ) {
    super(message);
  }
}
export async function api<T>(path: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers);
  if (init?.body) headers.set("Content-Type", "application/json");
  const response = await fetch(`/api/v1${path}`, {
    ...init,
    headers,
    credentials: "same-origin",
    cache: "no-store",
  });
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new ApiError(
      response.status,
      body.message ??
        body.title ??
        (response.status === 503
          ? "سرویس در دسترس نیست؛ دوباره تلاش کنید."
          : "دریافت اطلاعات ناموفق بود."),
    );
  }
  return response.status === 204 ? (undefined as T) : response.json();
}
export async function mutate<T>(
  path: string,
  method: string,
  body?: unknown,
  version?: string,
): Promise<T> {
  const session = await api<Session>("/auth/session");
  return api<T>(path, {
    method,
    headers: {
      "X-CSRF-TOKEN": session.csrfToken,
      ...(version ? { "If-Match": `"${version}"` } : {}),
    },
    ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
  });
}
export const publisherPath = (publisher: string) =>
  `/developer/publishers/${encodeURIComponent(publisher)}`;
export const stateLabels = {
  Draft: "پیش‌نویس",
  InReview: "در حال بررسی",
  Published: "منتشرشده",
  Revoked: "لغو انتشار",
};
export const faNumber = (n: number) => new Intl.NumberFormat("fa-IR").format(n);
