import assert from 'node:assert/strict';
const origin=process.env.APAZONE_ADMIN_ORIGIN??'http://127.0.0.1:3200';let count=0;
function check(ok,name){assert.ok(ok,name);console.log('PASS: '+name);count++;}
const get=path=>fetch(origin+path,{redirect:'manual'});
const root=await get('/');check([307,308].includes(root.status)&&root.headers.get('location')?.endsWith('/admin'),'Standalone root redirects to admin');
check((await get('/console')).status===404,'Developer console absent on admin host');check((await get('/api/v1/auth/session')).status===404,'Developer auth API absent on admin host');
const first=await get('/admin/login');const html=await first.text();check(first.status===200&&html.includes('lang="fa"')&&html.includes('dir="rtl"'),'Production login is Persian RTL');
const csp=first.headers.get('content-security-policy')??'';const nonce=csp.match(/'nonce-([^']+)'/)?.[1];check(nonce&&html.includes(`nonce="${nonce}"`),'HTML scripts use the request CSP nonce');check(!csp.includes('unsafe-eval')&&!csp.includes('unsafe-inline')&&csp.includes("frame-ancestors 'none'"),'Production CSP disallows eval, inline execution and framing');
check(first.headers.get('cache-control')?.includes('no-store'),'Admin page never cached');check(!first.headers.get('x-powered-by'),'Framework branding header disabled');check(first.headers.get('x-frame-options')==='DENY','Admin page denies framing');
const again=await get('/admin/login');check(again.headers.get('content-security-policy')!==csp,'CSP nonce changes per request');
const sessionResponse=await get('/api/v1/admin/auth/session');const session=await sessionResponse.json();check(sessionResponse.ok&&!session.authenticated&&!session.enrollment&&session.permissions.length===0&&!!session.csrfToken,'Admin session proxy returns anonymous CSRF session');
check((await get('/api/v1/admin/users')).status===401,'Admin data remains protected through Next proxy');
for(const path of ['/admin','/admin/users','/admin/publishers','/admin/apps','/admin/audit','/admin/security']){const r=await get(path);check(r.status===200&&r.headers.get('cache-control')?.includes('no-store'),'Dynamic protected shell renders: '+path);}
console.log(`RESULT: ${count} production admin web checks passed`);