import { randomBytes, randomUUID } from "node:crypto";
const origin = process.env.APAZONE_HTTP_ORIGIN ?? "http://127.0.0.1:3000";
let passed = 0;
function check(condition, name) { if (!condition) throw new Error(`FAIL: ${name}`); console.log(`PASS: ${name}`); passed++; }
function client() {
  const cookies = new Map();
  async function request(path, { method = "GET", body, csrf = false, headers = {} } = {}) {
    if (csrf) {
      const token = await request("/auth/session");
      headers["X-CSRF-TOKEN"] = token.body.csrfToken;
    }
    const response = await fetch(`${origin}/api/v1${path}`, { method, headers: { Cookie: [...cookies].map(([k,v]) => `${k}=${v}`).join("; "), ...headers, ...(body ? { "Content-Type": "application/json" } : {}) }, ...(body ? { body: JSON.stringify(body) } : {}), redirect: "manual" });
    for (const value of response.headers.getSetCookie()) { const entry = value.split(";")[0]; const i = entry.indexOf("="); cookies.set(entry.slice(0, i), entry.slice(i + 1)); }
    const content = await response.text();
    return { status: response.status, body: content && response.headers.get("content-type")?.includes("json") ? JSON.parse(content) : content, headers: response.headers };
  }
  return request;
}
const a = client(), b = client();
check((await a("/health/ready")).status === 200, "SQL readiness through web proxy");
check((await a("/auth/session")).body.authenticated === false, "Anonymous session");
check((await a("/developer/publishers")).status === 401, "Anonymous publisher API rejected");
const password = `${randomBytes(24).toString("base64")}Aa1!`;
const emailA = `smoke-${randomUUID()}@example.invalid`, emailB = `smoke-${randomUUID()}@example.invalid`;
check((await a("/auth/register", { method: "POST", body: { email: emailA, password } })).status === 400, "Registration requires CSRF");
check((await a("/auth/register", { method: "POST", csrf: true, body: { email: emailA, password, role: "Admin", isAdmin: true } })).status === 201, "Development registration");
check((await a("/auth/login", { method: "POST", csrf: true, body: { email: emailA, password: "Incorrect-Password12!" } })).status === 401, "Incorrect password rejected");
check((await a("/auth/login", { method: "POST", csrf: true, body: { email: emailA, password } })).status === 204, "Cookie sign-in");
check((await a("/auth/session")).body.authenticated === true, "Authenticated session");
check((await a("/auth/session")).body.isAdmin === false, "Regular signup cannot grant Admin role");
const publisher = await a("/developer/publishers", { method: "POST", csrf: true, body: { name: "DEMO ناشر تست HTTP" } });
check(publisher.status === 201, "Workspace persisted through HTTP");
const appsPath = `/developer/publishers/${publisher.body.id}/apps`;
const input = { platform: "Android", identity: `ir.apazone.smoke_${randomUUID().replaceAll("-", "")}`, title: "DEMO برنامه تست HTTP", summary: "داده آزمایشی", category: "ابزارهای کاربردی" };
check((await a(appsPath, { method: "POST", body: input })).status === 400, "Authenticated writes require CSRF");
const app = await a(appsPath, { method: "POST", csrf: true, body: input });
check(app.status === 201 && app.body.state === "Draft", "Draft creation");
check((await a(`${appsPath}/${app.body.id}`)).headers.has("etag"), "Read includes ETag");
check((await a(`${appsPath}?pageSize=101`)).status === 422, "HTTP pagination bound enforced");
check((await a(appsPath, { method: "POST", csrf: true, body: input })).status === 409, "HTTP duplicate identity rejected");
check((await a(appsPath, { method: "POST", csrf: true, body: { ...input, title: null } })).status === 422, "Missing required field returns validation error");
check((await a(appsPath, { method: "POST", csrf: true, body: { ...input, platform: 999 } })).status === 422, "Unknown platform rejected through HTTP");
check((await a(`${appsPath}/${app.body.id}`, { method: "PATCH", csrf: true, body: { title: input.title, summary: input.summary, category: input.category, description: "" } })).status === 428, "Edit requires If-Match");
const editInput = { title: "DEMO عنوان ویرایش‌شده", summary: input.summary, category: input.category, description: "ذخیره از مسیر واقعی وب و API" };
check((await a(`${appsPath}/${app.body.id}`, { method: "PATCH", csrf: true, headers: { "If-Match": `"${app.body.version}"` }, body: editInput })).status === 200, "Optimistic HTTP edit");
check((await a(`${appsPath}/${app.body.id}`, { method: "PATCH", csrf: true, headers: { "If-Match": `"${app.body.version}"` }, body: editInput })).status === 409, "Stale HTTP edit rejected");
check((await b("/auth/register", { method: "POST", csrf: true, body: { email: emailB, password } })).status === 201, "Second tenant registration");
check((await b("/auth/login", { method: "POST", csrf: true, body: { email: emailB, password } })).status === 204, "Second tenant sign-in");
check((await b(appsPath)).status === 404, "Cross-tenant HTTP access rejected");
check(!(await a(`/catalog?search=${encodeURIComponent(input.identity)}`)).body.items.length, "Public API does not expose draft");
check((await a("/auth/logout", { method: "POST", csrf: true })).status === 204, "Session sign-out");
check((await a("/developer/publishers")).status === 401, "Signed-out cookie cannot access publisher data");
console.log(`RESULT: ${passed} HTTP checks passed. Isolated DEMO users and draft retained in the development database.`);