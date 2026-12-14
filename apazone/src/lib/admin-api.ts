import type { components } from "./generated/api";
import { api } from "./api";
type S = components["schemas"];
export type AdminSession =
  S["Apazone.Api.Controllers.AdminAuthController.SessionDto"];
export type AdminUser = S["Apazone.Application.Admin.AdminUserDto"];
export type AdminUserDetail = S["Apazone.Application.Admin.AdminUserDetailDto"];
export type AdminDashboard = S["Apazone.Application.Admin.AdminDashboardDto"];
export type AdminPublisher = S["Apazone.Application.Admin.AdminPublisherDto"];
export type AdminApp = S["Apazone.Application.Admin.AdminAppDto"];
export type AdminAudit = S["Apazone.Application.Admin.AdminAuditDto"];
export const adminApi = <T>(path: string, init?: RequestInit) =>
  api<T>(`/admin${path}`, init);
export async function adminMutate<T>(
  path: string,
  method: string,
  body: unknown,
  version?: string,
  key?: string,
): Promise<T> {
  const session = await adminApi<AdminSession>("/auth/session");
  return adminApi<T>(path, {
    method,
    headers: {
      "X-CSRF-TOKEN": session.csrfToken,
      ...(version ? { "If-Match": `"${version}"` } : {}),
      ...(key ? { "Idempotency-Key": key } : {}),
    },
    body: JSON.stringify(body),
  });
}
export const roleNames = [
  "Admin",
  "UserAdmin",
  "Moderator",
  "Auditor",
] as const;
export const roleLabels: Record<string, string> = {
  Admin: "مدیر کل",
  UserAdmin: "مدیر کاربران",
  Moderator: "ناظر محتوا",
  Auditor: "بازرس",
};
export const date = (value: string | null | undefined) =>
  value
    ? new Intl.DateTimeFormat("fa-IR", {
        dateStyle: "medium",
        timeStyle: "short",
        timeZone: "Asia/Tehran",
      }).format(new Date(value))
    : "—";
