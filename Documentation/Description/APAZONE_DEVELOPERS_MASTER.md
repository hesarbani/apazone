# APAZONE Developer Console | سند اجرایی صفر تا صد
نسخه ۱.۲ — مکمل سند اصلی V2، نه جایگزین آن. زبان محصول فارسی، بازار ایران، اپلیکیشن موبایل برای Android و iOS؛ وب‌سایت و پنل توسعه‌دهندگان تحت وب responsive. انتشار فایل برنامه‌های فروشگاه طبق چرخه فعلی Android و Windows است؛ روش توزیع و نصب برنامه‌ها در کلاینت iOS باید جداگانه مشخص شود. نام برند پنل APAZONE Studio و نام فنی apps/developer (Developers نام پوشه مرجع طراحی پنل است). همه الزامات زیر backlog اجرایی هستند، نه ادعای پیاده‌سازی.

گزارش وضعیت واقعی پیاده‌سازی: [STATUS](../../docs/developer/STATUS.md)؛ وجود یک الزام در این سند به معنی تکمیل آن نیست.

## ۱. دستور کار Codex
ابتدا AGENTS.md موجود در ریشه پروژه، سند اصلی V2 و این سند و design/INDEX.md را بخوان. git status، ساختار مخزن، نسخه ابزارها، migrationها، قراردادهای API و design tokens را بررسی کن. اگر پروژه خالی است طبق سند اصلی bootstrap کن؛ اگر موجود است از هسته فعلی استفاده کن و هیچ دیتابیس، auth یا ledger موازی نساز. تغییر مخرب یا حذف فایل کاربر ممنوع. در docs/developer/STATUS.md وضعیت هر task، فایل تغییر یافته، تست اجراشده، نتیجه واقعی، blocker و قدم بعدی را ثبت کن. ADR برای تصمیم ناسازگار با سند اصلی؛ قبل از هزینه، سرویس واقعی، تغییر مخرب یا انتشار عمومی تأیید بگیر. هیچ credential، کلید امضا، داده واقعی یا token در git. قابلیت ناقص با feature flag خاموش و وضعیت صریح؛ mock فقط dev/test. هر مرحله یک vertical slice قابل اجرا با UI، API، DB، authorization و تست. اگر محیط ابزار لازم ندارد گزارش کن؛ موفقیت جعلی ممنوع.

## ۲. معماری و اتصال‌ها
### مسیرهای اصلی پیاده‌سازی
طبق ساختار تعیین‌شده مالک پروژه، بک‌اند در API/، فرانت‌اند وب در apazone/، اپلیکیشن Android در Android/ و اپلیکیشن iOS در IOS/ پیاده‌سازی می‌شوند. نام‌های پوشه با همین نگارش حفظ شوند. مسیرهای apps/developer، apps/admin، apps/worker و packages/* در این سند توصیف منطقی اجزا هستند؛ پیش از ایجاد پروژه باید به این چهار ریشه نگاشت شوند و ریشه موازی ساخته نشود. کد پنل توسعه‌دهندگان و وب‌سایت در ریشه فرانت‌اند apazone/ سازمان‌دهی می‌شود؛ لایه‌ها و Worker بک‌اند زیر API/ قرار می‌گیرند. تعیین این مسیرها به‌تنهایی دستور اجرای برنامه‌ها نیست.

- Next.js App Router + TypeScript strict، React، Tailwind یا CSS tokens مشترک، React Hook Form + Zod برای UX، TanStack Query برای cache سمت کلاینت، جدول TanStack، نمودار accessible (ECharts یا Recharts پس از بررسی). pnpm lockfile، نسخه سازگار تثبیت شود. بک‌اند ASP.NET Core با C#، REST /api/v1 و OpenAPI؛ کلاینت TypeScript generated در packages/contracts. معماری Clean Architecture با CQRS و Mediator، در قالب modular monolith؛ SQL Server با EF Core و migrations. Redis برای cache، S3-compatible برای فایل‌ها و OpenSearch برای جست‌وجو. پردازش پس‌زمینه با .NET Worker Service و transactional outbox؛ استقرار API روی Windows Server و IIS با ASP.NET Core Hosting Bundle. سرویس جدید فقط با ADR.
- apps/developer: app/(auth), app/(console), features/{apps,releases,analytics,finance,ads,publisher,team,api,security,support}, components, lib, tests. API/: solution بک‌اند شامل Apazone.Domain، Apazone.Application، Apazone.Infrastructure، Apazone.Api و Apazone.Worker؛ worker برای ingestion, scan, analytics, notifications, reconciliation. packages/ui و packages/config مشترک با فروشگاه. apps/admin برای بازبینی مستقل. مسیرهای واقعی repo اولویت دارند.
- Clean Architecture: لایه Domain شامل مدل و قواعد کسب‌وکار و مستقل از framework و persistence؛ Application وابسته به Domain و شامل use caseها، Command/Query، handlerها و interfaceها؛ Infrastructure پیاده‌ساز interfaceهای Application برای EF Core/SQL Server، storage و providerها. Api مسئول HTTP، auth middleware و composition root است؛ منطق کسب‌وکار در controller قرار نمی‌گیرد. Worker از Application و Infrastructure مشترک استفاده می‌کند. مسیرهای پیشنهادی با ساختار واقعی API/ تطبیق داده شوند.
- CQRS: عملیات نوشتن با Command و خواندن با Query از طریق Mediator به handler مربوط dispatch شوند؛ در شروع یک SQL Server مشترک، بدون الزام به دیتابیس جدا یا event sourcing. Mediator درون‌پردازه‌ای است و جایگزین صف یا outbox نیست؛ package و نسخه سازگار هنگام پیاده‌سازی ثبت شود. pipeline behaviorها برای validation، authorization در سطح use case، logging بدون PII و transaction فرمان‌های تغییردهنده؛ queryها read-only با projection مناسب. تغییر داده، ledger، audit و outbox مرتبط در یک transaction اتمیک ثبت شوند؛ handlerها مستقل از HTTP و قابل تست باشند.
- پیشنهاد دامنه developers.<domain>؛ store و admin دامنه/مسیر جدا، بدون فرض دامنه ثبت‌شده. IIS با TLS برای API و reverse proxy مسیرهای لازم، cookie host-only، SSO با redirect allowlist و code یکبارمصرف/PKCE، نه token در URL؛ CSRF، CSP، CORS محدود. session و کاربران مشترک؛ عضویت ناشر جدا از نقش مدیر فروشگاه. BFF در صورت نیاز با قرارداد موجود، بدون منطق مالی تکراری.
- انتشار: Studio → API → storage قرنطینه → worker اسکن → Admin review → انتشار immutable → outbox → catalog/search/CDN → Android/Windows/Web. بازخورد دانلود/نصب/خرید → event pipeline → analytics تجمیعی و ledger → Studio. تیکت → support مشترک؛ پاسخ مدیر → notification. تغییر وضعیت و revoke در همه کلاینت‌ها enforce شود حتی در تأخیر index.
- Mermaid برای مستندات معماری در repo:
```mermaid
flowchart LR
 S[Studio] --> A[ASP.NET Core API]
 A --> M[Mediator / CQRS]
 M --> H[Application handlers]
 H --> D[(SQL Server)]
 H --> Q[Background queue]
 Q --> W[Isolated scanner]
 W --> R[Admin review]
 R --> P[Published storage]
 P --> C[CDN]
 H --> O[Transactional outbox]
 O --> I[Search index]
 C --> U[Android / Windows / Web]
 U --> A
```

## ۳. طراحی، Figma و سیستم بصری
مرجع طراحی موجود در Documentation/Figma قرار دارد: Application برای اپلیکیشن موبایل هر دو پلتفرم Android و iOS، Web برای وب‌سایت و Developers برای پنل توسعه‌دهندگان APAZONE Studio. در موجودی فعلی Application شامل ۱۲ تصویر PNG، Web شامل ۱۳ تصویر PNG و Developers شامل ۶ تصویر PNG است. طراحی هر بخش از پوشه مربوط به خودش خوانده شود؛ در موبایل، طرح مشترک با رفتار و navigation مناسب هر پلتفرم تطبیق داده شود. نمونه بازار فقط مرجع معماری اطلاعات است؛ برند، متن و دارایی‌های آن کپی نشوند. تصاویر اپازون ماکاپ raster هستند نه Figma editable. در فایل‌های فعلی، خروجی‌های PNG طراحی موجود است؛ فایل editable با پسوند .fig یا URL و node ID ثبت‌شده موجود نیست. اگر مالک بعداً URL و دسترسی Figma/MCP داد، ابتدا get metadata و frameها با دسترسی read-only، سپس map route→frame/node، export asset مجاز و ثبت revision در design/INDEX.md؛ token را در secret store نگه دار. بدون دسترسی، از PNG محلی در Documentation/Figma استفاده کن و هرگز لینک جعلی نساز. در صورت نبود تصویر مستقل، layout از componentهای مشترک ساخته و در design/gaps.md ثبت شود. تصویر کامل را به عنوان background رابط استفاده نکن؛ متن، فرم، نمودار و دکمه واقعی باشند. ابتدا shell و سه صفحه اصلی را برای تطبیق بصری screenshot بگیر.
- RTL واقعی html lang=fa dir=rtl؛ سایدبار سمت راست 248–264px، header 64px، content padding 24px، grid 12 ستون، gap 16px؛ موبایل drawer راست و جدول scroll با header ثابت. عرض‌های تست 360/768/1024/1440/1920. از logical properties و bidi isolate برای package ID، API key و مبلغ استفاده کن.
- tokens پیشنهادی بر اساس ماکاپ: bg #0D0A1D، sidebar #17102D، surface #20163A، border #49316D، primary #8239E9، gradient #A84BFF→#5315B8، text #F5F1FF، muted #B9AFCE، success #36E6B4، warning #F4C45C، danger #FF6685. با tokens هسته reconcile و کنتراست WCAG AA را اندازه بگیر. Vazirmatn دارای مجوز، fallback sans-serif؛ فونت را با مجوز وارد کن. radius 12/16، spacing 4/8، آیکون outline یکدست، glow فقط CTA/hero؛ نمودارها با label و جدول جایگزین. تم روشن اختیاری پس از تکمیل تاریک؛ reduced motion و focus visible.
- AppShell، SidebarGroup، Breadcrumb، PageHeader، MetricCard، ChartPanel، DataTable، FilterBar، StatusBadge، Stepper، UploadDropzone، EmptyState، ErrorState، Skeleton، ConfirmDialog، Toast، Pagination، Money، Date، PermissionGate، AuditTimeline. Storybook یا catalog محلی؛ visual regression. همه صفحات loading/empty/error/403/offline/stale/success، retry و حفظ فرم؛ keyboard و screen reader. تاریخ UTC ذخیره، شمسی و Asia/Tehran نمایش، ریال integer و تومان صریح، عدم تبدیل دوباره. داده نمایشی با DEMO.

## ۴. معماری اطلاعات و ماتریس صفحات
منوهای آشنا از نمونه بازار، به‌علاوه امکانات اختصاصی؛ ترتیب پیشنهادی زیر است، نه ادعای تطابق کامل با نسخه زنده بازار. مسیرها نسبت به /console هستند. هر ردیف باید route مستقل یا tab deep-linkable، مجوز، API و تست داشته باشد.

| مسیر | عنوان | رفتار و معیار پذیرش |
|---|---|---|
| / | داشبورد | KPI واقعی دانلود، نصب تأییدشده، درآمد، وضعیت بررسی، کارهای لازم، نمودار بازه و آخرین فعالیت؛ لینک drill-down |
| /apps | برنامه‌ها | فهرست tenant، جست‌وجو، فیلتر پلتفرم/وضعیت، pagination، افزودن و ویرایش |
| /apps/new | افزودن برنامه | wizard قابل ذخیره و ادامه، انتخاب Android/Windows، مالکیت و شناسه یکتا |
| /apps/:id/listing | صفحه فروشگاه | عنوان، توضیح کوتاه/بلند، دسته، برچسب، آیکون، screenshot، ویدیو مجاز، پیش‌نمایش، ترجمه |
| /apps/:id/releases | نسخه‌ها | تاریخچه immutable، کانال، changelog، rollout، توقف و وضعیت بررسی |
| /apps/:id/releases/new | ارسال نسخه | multipart/resume، checksum، metadata، اسکن، submit، خطای قابل اقدام |
| /apps/:id/pricing | قیمت و محصولات | رایگان/پولی، قیمت زمان‌دار، IAP مصرفی/غیرمصرفی، اشتراک محصول، sandbox |
| /apps/:id/compliance | قوانین محتوا | رده سنی، privacy URL، مجوزها، data safety، مالکیت، حقوق نشر |
| /apps/:id/reviews | نظرات | پاسخ ناشر، گزارش تخلف، فیلتر، بدون حذف یا تغییر امتیاز کاربر |
| /analytics | آمار | بازه، app/platform/version، دانلود/نصب/فعالیت، funnel و export CSV |
| /analytics/quality | کیفیت | crash/ANR فقط با SDK و consent، نسخه/OS، sample threshold و خطای داده |
| /finance/sales | گزارش فروش | gross/net، refund، commission، tax، فیلتر و export |
| /finance/balance | وضعیت مالی | pending/available/reserved، ledger read-only و تاریخ تطبیق |
| /finance/payouts | تسویه | حساب تأییدشده، درخواست idempotent، وضعیت و رسید |
| /finance/invoices | فاکتورها | شماره یکتا، PDF مجاز، تاریخچه اصلاح/credit note |
| /ads/campaigns | کمپین‌ها | فهرست، فیلتر، metrics، pause/resume، بررسی محتوا |
| /ads/campaigns/new | ایجاد کمپین | هدف، app، placement، creative، بازه، بودجه، preview و submit |
| /ads/budget | بودجه تبلیغات | شارژ از درگاه، spend/reserve، سقف و هشدار، بدون برداشت نامعتبر |
| /publisher/profile | اطلاعات ناشر | حقیقی/حقوقی، نام نمایشی، تماس، برند، وضعیت تأیید |
| /publisher/verification | احراز هویت | مدارک خصوصی، وضعیت، دلیل رد، ارسال اصلاحیه |
| /publisher/contracts | قراردادها | نسخه قرارداد، تاریخ اثر، پذیرش صریح، دانلود و تاریخچه |
| /publisher/bank | حساب بانکی | شبا masked، تأیید مالکیت، MFA و بررسی تغییر |
| /team | اعضای توسعه‌دهنده | دعوت، نقش، scope برنامه، revoke، انتقال مالکیت کنترل‌شده |
| /api/developer | API توسعه‌دهندگان | کلید scoped، ایجاد/rotation/revoke، sandbox، rate limits |
| /api/publisher | API ناشر | گزارش و انتشار CI با scope جدا، مستندات و نمونه curl |
| /api/webhooks | وب‌هوک | event selection، secret rotation، test، delivery log و replay محدود |
| /docs | مستندات | quickstart، SDK، OpenAPI، خطاها، changelog، مثال‌های sandbox |
| /security | امنیت و بررسی | نتیجه اسکن، شواهد قابل نمایش، اصلاحیه، اعتراض، revoke notice |
| /support | پشتیبانی | تیکت، thread، attachment امن، وضعیت و SLA هدف |
| /support/faq | سوالات متداول | جست‌وجو و دسته‌بندی، محتوا قابل مدیریت |
| /support/contact | تماس با ما | کانال‌های تأییدشده، فرم تماس و ساعات واقعی |
| /ai | دستیار توسعه‌دهنده | پیشنهاد listing، توضیح گزارش، تحلیل آمار مجاز، draft بدون انتشار خودکار |
| /notifications | اعلان‌ها | read/unread، فیلتر، deep link مجاز، ترجیحات |
| /settings | تنظیمات | زبان، تم، session، MFA، privacy، خروجی داده |
| /audit | تاریخچه فعالیت | actor/action/resource/time، فیلتر و export مجاز |

صفحات عمومی /login، /register، /verify، /forgot-password، /invite/:token، /onboarding و /403/404/500. مسیر مستقیم بدون عضویت نباید اطلاعات ناشر افشا کند. sidebar گروه‌بندی: برنامه‌ها، آمار، مالی، تبلیغات، حساب ناشر، تیم، API، امنیت، راهنما، AI، تنظیمات؛ زیرمنوها قابل جمع شدن، active state از route، badge واقعی. دسترسی با role، نه صرفاً پنهان کردن منو.

## ۵. احراز هویت و چندمستاجری
ثبت حساب مشترک اپازون، OTP با TTL و سقف تلاش، email verification اختیاری، MFA TOTP یا WebAuthn برای مالک/مالی/انتشار حساس؛ recovery codes هش‌شده، session revoke. onboarding: پذیرش شرایط → ساخت سازمان → نوع ناشر → مدارک → قرارداد → حساب بانکی در صورت فروش → بررسی. پیش‌نویس قبل از تأیید مجاز، انتشار/تسویه فقط پس از شرایط لازم. دعوت یکبارمصرف expiring و bound به email/phone؛ حذف آخرین owner ممنوع؛ انتقال مالکیت با reauth و پذیرش طرف مقابل. سازمان فعال در context سرور، org_id از body قابل اعتماد نیست؛ همه queryها tenant-scoped، فیلترهای tenant در EF Core و authorization در Application handlerها؛ SQL Server RLS در صورت نیاز با طراحی SESSION_CONTEXT و تست connection pooling. نقش‌ها:
| نقش | اختیار |
|---|---|
| Owner | مدیریت سازمان و نقش‌ها، عملیات حساس با MFA |
| Publisher admin | مدیریت برنامه و تیم محدود، بدون انتقال مالکیت |
| Release manager | upload/submit/rollout برنامه مجاز، نه تأیید نهایی |
| Content editor | listing و پاسخ نظر، نه انتشار binary |
| Analyst | آمار تجمیعی read-only |
| Finance | فروش و درخواست تسویه، نه تأیید پرداخت خودش |
| Ads manager | کمپین و بودجه محدود |
| Support | پاسخ نظر/تیکت، بدون اطلاعات مالی حساس |
| API service account | فقط scopes و app IDs تعیین‌شده |
مدیر کل اپازون عضو این نقش‌ها نیست؛ approval و payout از admin با policy جدا. audit برای تغییر نقش، بانک، کلید، انتشار، قیمت، قرارداد، خروجی حساس. تست cross-tenant برای هر resource و nested ID.

## ۶. مدل داده و invariants
از جدول‌های اصلی V2 استفاده کن؛ افزونه‌های زیر با migration و FK/index/unique. شناسه Guid از نوع uniqueidentifier، timestamps UTC با datetime2، optimistic concurrency برای draft با rowversion و نگاشت به ETag/If-Match؛ EF Core migrations با بررسی SQL تولیدشده. حذف نرم فقط جایی که لازم؛ داده مالی immutable. همه رکوردهای tenant-owned دارای org_id یا رابطه قابل اثبات. index (org_id,status,created_at)، cursor stable با id tie-breaker.
| موجودیت | فیلدها و قاعده |
|---|---|
| publisher_profiles | org_id unique, type, display_name, verification_state |
| verification_cases/documents | private object key, checksum, state, reviewer, expiry, reason؛ دسترسی محدود |
| contracts/contract_acceptances | version, hash, effective_at, actor, accepted_at؛ immutable |
| bank_accounts | encrypted identifier, masked display, verified_at, state؛ تغییر نیازمند review |
| invitations/membership_scopes | token_hash, expires_at, role, app_id؛ unique pending invite |
| apps/app_localizations | platform, identity, slug, org_id, title, privacy_url, age_rating؛ unique platform identity |
| listing_revisions/media | draft_version, locale, object_key, alt, state؛ published snapshot |
| releases/artifacts/upload_sessions | version_code/version_name, channel, signer, hash, size, state, upload expiry؛ immutable artifact |
| rollout_rules | release_id, percentage, cohort_seed, state, revision؛ 0..100 |
| moderation_cases/scan_results | reason codes, evidence, scanner version, decision, actor |
| analytics_events/aggregates | event_id unique, app_id, event_type, day, dimensions, consent, count؛ dedup |
| products/prices/orders/entitlements | price snapshot, currency, type, status؛ shared billing |
| ledger_accounts/entries | transaction_id, debit/credit integer IRR؛ balanced atomic |
| payout_requests/refunds/invoices | idempotency, state, approvals, ledger refs؛ unique provider ref |
| campaigns/ad_creatives/ad_events | budget, reserved, spend, targeting, status, event_id unique |
| api_credentials | prefix, hash, scopes, app_ids, expiry, revoked_at؛ secret once |
| webhook_endpoints/deliveries | encrypted secret, event_id, attempt, status, next_retry |
| review_replies/tickets/messages | actor, content, status, visibility, attachment refs |
| audit_logs/outbox | actor, action, resource, trace_id, event_id, delivery state |
مبالغ مثبت و currency=IRR، دفترکل دوطرفه؛ هیچ update مستقیم balance از UI. event schema version، idempotency unique per org/operation/key، hash درخواست برای جلوگیری از reuse با payload متفاوت. PII retention و deletion با بررسی تعهد مالی/حقوقی؛ audit بدون secrets.

## ۷. API اجرایی
Prefix /api/v1؛ مسیرهای زیر پیشنهادی و باید با endpointهای موجود V2 reconcile شوند. OpenAPI source of truth، generated client، DTO validation و validation فرمان/پرس‌وجو در pipeline Mediator، نگاشت DTO به Command/Query در API، cursor pagination، error {code,message,traceId,fieldErrors}؛ 401/403/404/409/422/429/503 معنادار. request ID، rate limit و Retry-After. PATCH با If-Match برای draft، Idempotency-Key برای POST حساس. هیچ endpoint بدون auth/ownership test.
| Method + route | ورودی/خروجی و کنترل |
|---|---|
| GET /developer/dashboard | org context, range → KPIs, freshness, tasks |
| GET/POST /developer/apps | filter یا platform/identity/title → list/app؛ create scope |
| GET/PATCH /developer/apps/:id | draft fields + revision → app؛ ownership |
| PUT /developer/apps/:id/listing | localized metadata/media IDs → draft revision |
| POST /developer/apps/:id/releases | version/channel/changelog → release draft |
| POST /developer/releases/:id/uploads | size/type/hash → upload session + signed part URLs |
| POST /developer/uploads/:id/complete | parts/checksum → quarantined artifact؛ server verify |
| POST /developer/releases/:id/submit | draft revision → review case؛ KYC/contract gate |
| GET /developer/releases/:id | state, scan summary, reviewer feedback |
| POST /developer/releases/:id/withdraw | reason → state; policy check |
| PATCH /developer/releases/:id/rollout | percent/state → revision; approved only |
| POST /developer/cases/:id/appeal | explanation/evidence → appeal case |
| GET /developer/analytics | range, dimensions → aggregates, freshness |
| POST /developer/exports | type, filters → async job; GET /developer/exports/:id |
| GET /developer/finance/{sales,balance,invoices,payouts} | scoped reports, cursor |
| POST /developer/payouts | amount_irr, verified_bank_id → reserved request |
| GET/POST /developer/campaigns | filters or campaign draft → list/draft |
| POST /developer/campaigns/:id/{submit,pause,resume} | policy and budget checks |
| GET/PATCH /developer/publisher | masked profile/draft update |
| POST /developer/verification | document refs → review case |
| POST /developer/contracts/:id/accept | version/hash → acceptance |
| POST /developer/team/invitations | recipient, role, app scope → invite |
| PATCH/DELETE /developer/team/members/:id | role/scope or revoke; owner guard |
| GET/POST /developer/api-keys | metadata or scope/expiry → secret once |
| DELETE /developer/api-keys/:id | revoke immediately |
| GET/POST /developer/webhooks | metadata or endpoint/events → configured endpoint |
| POST /developer/webhooks/:id/test | safe test event → delivery ID |
| GET/POST /developer/support/tickets | filters or subject/category/body → ticket |
| POST /developer/support/tickets/:id/messages | body/attachment IDs → message |
| PUT /developer/reviews/:id/reply | sanitized text → reply |
| POST /developer/ai/chat | prompt + permitted context refs → answer with sources |
| GET /developer/audit | filters → scoped events |
Admin endpoints separately approve/reject/revoke, KYC decisions, finance approvals, ads moderation. Public catalog must not expose drafts. SDK endpoints for purchase verification/consume and entitlement use existing billing contracts. Document request/response examples and contract tests, no secret in examples.

## ۸. چرخه انتشار و فایل‌ها
Wizard: ۱ platform و مالکیت ۲ listing/media ۳ binary/version ۴ privacy/permissions/age ۵ pricing/availability ۶ preview/checklist ۷ submit. autosave debounced با revision، resume، unsaved warning. upload direct multipart به quarantine، quota per org، expiry/abort cleanup، content magic، checksum SHA256 سمت سرور، محدودیت zip expansion/paths/symlink. فایل‌های رسانه re-encode و EXIF حذف؛ SVG sanitize یا ممنوع. Worker isolated non-root، شبکه بسته، resource/time limit، no execution روی میزبان. APK: apksigner، manifest، packageName، versionCode monotonic، min/target SDK، ABI، signer lineage؛ کلید خصوصی ناشر درخواست نشود. AAB و split APK تا gate طراحی امن غیرفعال. Windows: MSI/MSIX/EXE فقط format allowlist و حقوق توزیع، Authenticode verification، publisher cert و timestamp chain، architecture/min OS، hash، تحلیل static و sandbox جدا در صورت تأیید؛ فایل unsigned طبق policy رد یا review ویژه، هرگز نشان verified جعلی. ZIP portable در فاز بعد با policy. اسکن AV/YARA و metadata؛ timeout/unknown = quarantine. گزارش امنیتی تضمین پاک بودن نیست.
State machine: draft → uploaded → quarantined → scanning → review → approved → published. needs_changes/rejected از review؛ resubmit با revision جدید؛ withdrawn قبل انتشار؛ revoked پس از انتشار توسط admin. انتقال فقط command مجاز، transaction + audit + outbox. approved به معنی public نیست تا publish job موفق. staged rollout cohort پایدار، beta با opt-in، توقف rollout؛ downgrade خودکار ممنوع. emergency revoke توقف grant، CDN purge و index update، notification؛ فایل نصب‌شده از راه دور حذف نمی‌شود. تست signer mismatch، duplicate identity، race submit، scan timeout، revoke و eventual consistency. اعتراض با دلیل و reviewer مستقل در صورت امکان.

## ۹. آمار و کیفیت
تعریف metric: download_started ≠ download_completed ≠ install_confirmed؛ نصب فقط callback معتبر کلاینت با محدودیت سیستم، نه حدس. active users فقط telemetry مجاز و consent؛ فروش از verified ledger. event_id dedup، server timestamp و client timestamp محدود، schema version، bot filtering، aggregate روزانه و backfill idempotent. گزارش per app/platform/version/channel، مقایسه دوره، conversion با denominator مشخص، timezone، freshness و sample size. داده شخصی کاربران یا device IDs خام به ناشر نده؛ حداقل گروه پیشنهادی 20 برای ابعاد حساس، suppression. CSV با UTF-8 BOM، escape formula injection، export async با URL کوتاه‌عمر و audit. crash SDK opt-in و redaction؛ عدم وجود داده را صفر قطعی نشان نده. نمودار accessible و table alternative. تست late events، duplicate، timezone، refund adjustment و isolation.

## ۱۰. مالی، فروش، SDK و تسویه
سهم پلتفرم/ناشر، مالیات، حداقل تسویه، دوره hold و refund policy configurable و نسخه‌دار؛ نرخ واقعی قبل از قرارداد تعیین شود. قیمت integer IRR، UI تومان. order snapshot immutable. درگاه ایرانی adapter create/verify/refund/reconcile؛ callback صرفاً سیگنال، verify server-to-server مبلغ/شناسه/currency؛ duplicate و replay بدون double credit. دفترکل balanced atomic، settlement reconciliation روزانه، refund reversal نه حذف. مثال sandbox: فروش ۱۰۰۰۰۰ ریال، کارمزد فرضی ۱۵۰۰۰، بدهی ناشر ۸۵۰۰۰ قبل مالیات؛ این نرخ واقعی نیست. payout: requested→reserved→review→approved→processing→paid/failed/rejected؛ reserve اتمیک و lock، تأیید دو نفره، تغییر شبا MFA و hold قابل تنظیم، failure release reserve با ledger reversal. receipt و invoice شماره یکتا، PDF فارسی با فونت مجاز، اصلاح با credit note، دسترسی tenant. اطلاعات کارت ذخیره نشود. خرید درون‌برنامه‌ای: SDK Kotlin با sample app، sandbox keys، purchase token verify server-side، consume idempotent، non-consumable restore، subscription expiry/cancel؛ Windows SDK در فاز بعد با قرارداد مشترک. اشتراک ویژه اپازون متعلق به فروشگاه است، درآمد ناشر فقط طبق قرارداد واقعی؛ از درآمد فرضی اشتراک در ماکاپ استفاده نکن. آزمون callback duplicate، مبلغ غلط، concurrent payout، refund بعد تسویه، reconciliation mismatch، عدم توازن ledger.

## ۱۱. تبلیغات
Campaign draft→review→scheduled→active→paused/completed/rejected؛ هدف نصب/نمایش/کلیک، placement allowlist، creative review، budget daily/total، timezone، start/end، bid policy. رزرو و spend اتمیک با ledger مشترک؛ dedup impression/click/conversion، anti-fraud، سقف نمایش، contextual targeting، عدم هدف‌گیری حساس/کودکان. تبلیغ با برچسب واضح در فروشگاه، رتبه organic مستقل. پیش‌بینی reach فقط تخمین با فرض‌ها. توقف هنگام اتمام بودجه یا revoke app. شارژ بودجه فقط verified payment. گزارش CTR=click/impression و CPA=spend/conversion با denominator صفر → ناموجود. تست race بودجه، duplicate click، creative rejected، pause و refund.

## ۱۲. API ناشر، webhook و CI/CD ناشر
کلید تصادفی قوی، prefix و hash، نمایش یک‌بار، expiry/rotation/revoke، scopes apps:read, releases:write, analytics:read, billing:verify جدا، app allowlist و rate limit. کلید prod/test جدا؛ هیچ کلید در browser bundle. API ناشر برای automation انتشار و گزارش، API توسعه‌دهنده برای billing/SDK؛ permission جدا. نمونه CI: build/sign در سیستم ناشر → upload → finalize → submit؛ approval انسانی باقی می‌ماند. webhook events release.status_changed, app.revoked, payout.status_changed, order.refunded؛ HMAC روی raw body + timestamp، event ID، retry exponential محدود/DLQ، delivery logs redacted، receiver idempotency. SSRF protection: HTTPS، DNS/IP validation در هر redirect و connect، private/link-local/metadata block، timeout/size limit؛ تست endpoint داخلی. مستندات OpenAPI، curl و Kotlin/TypeScript نمونه با placeholder، changelog و deprecation policy.

## ۱۳. پشتیبانی، اعلان، AI
تیکت با دسته انتشار/مالی/فنی/امنیت، priority، thread، SLA هدف قابل تنظیم، attachment قرنطینه و ACL، internal note فقط admin، reopen/close و feedback. FAQ و تماس از CMS مجاز؛ شماره و ساعات ساختگی ممنوع. اعلان in-app و email/SMS adapter، preference، dedup، retry، deep link scoped؛ پیام امنیتی ضروری طبق policy. AI چندارائه‌دهنده با adapter و feature flag، quota per org، budget cap، timeout، fallback؛ RAG فقط docs و داده مجاز tenant، cite منابع داخلی، prompt injection defense، عدم ارسال مدارک/کلید/فایل binary به مدل خارجی. کاربرد: draft توضیح، ترجمه، توضیح rejection، تحلیل trend، پیشنهاد checklist؛ هیچ publish/price/payout/role change خودکار. خروجی AI نیازمند تأیید انسانی؛ عدم تولید نظر جعلی یا ادعای امنیت قطعی. ارزیابی فارسی و cross-tenant leakage tests.

## ۱۴. امنیت، حریم خصوصی و حقوق
Threat model STRIDE، OWASP ASVS/API Top 10، deny-by-default، MFA، session rotation، CSRF/XSS/SSRF/SQLi/IDOR، rate limit، CSP، HSTS، secrets manager، encryption at rest/in transit، least privilege. KYC مدارک در bucket جدا private، presigned کوتاه، audit مشاهده، retention محدود؛ PII در logs/analytics ممنوع. export/delete account با تأیید و بررسی نگهداری قانونی. audit append-only، admin نمی‌تواند حذف کند. دو نفره برای payout، revoke حساس، تغییر policy مالی. SBOM، dependency/secret/SAST/container scan، signed build artifacts، branch protection. حقوق توزیع نرم‌افزار، قرارداد ناشر، privacy، مالیات، مصرف‌کننده، سیاست محتوا، شکایت copyright و appeal با بررسی حقوقی ایران قبل launch؛ هیچ ادعای انطباق قطعی. incident response: isolate/revoke/notify/evidence/postmortem. تست فقط محیط مجاز.

## ۱۵. زیرساخت و سرویس‌های واقعی
محیط dev: ASP.NET Core API و .NET Worker به‌صورت local یا container؛ Docker Compose برای SQL Server، Redis، S3-compatible و سرویس‌های سازگار محیط، OpenSearch profile و developer/admin/web. سازگاری SQL Server container با محیط Docker بررسی شود؛ SQL Server محلی جایگزین مجاز است. staging/prod روی Windows Server، API پشت IIS با ASP.NET Core Hosting Bundle و app pool اختصاصی؛ Worker به‌صورت Windows Service مستقل از چرخه عمر IIS با identity و مجوز محدود. Next.js با runtime مستقل و reverse proxy در صورت نیاز. محیط‌ها جدا، private network، TLS، object quarantine/published/KYC جدا، CDN فقط published. .env.example شامل ConnectionStrings__DefaultConnection, REDIS_URL, S3_ENDPOINT, S3_BUCKET_QUARANTINE, S3_BUCKET_PUBLISHED, S3_BUCKET_KYC, S3_ACCESS_KEY, S3_SECRET_KEY, AUTH_ISSUER, SESSION_SECRET, SMS_PROVIDER, PAYMENT_PROVIDER, AI_PROVIDER, AI_API_KEY, PUBLIC_STUDIO_URL, PUBLIC_STORE_URL, OTEL_EXPORTER_OTLP_ENDPOINT؛ تنظیمات بک‌اند با appsettings، environment variables مطابق .NET configuration و secret store محیط؛ نام‌ها با repo تطبیق، هیچ مقدار واقعی. provider registry برای SMS/KYC/payment/email/AI/scanner/storage؛ dev adapters مشخص، prod fail closed اگر config ناقص. انتخاب ارائه‌دهنده ایران بر اساس دسترسی، قرارداد، هزینه و sandbox؛ نیاز به تأیید مالک. هزینه compute/DB/storage/egress/scan/SMS/AI، quota و alert. OpenTelemetry trace/metrics/logs، queue lag، scan timeout، payout mismatch، auth abuse، error rate؛ PII redaction. backup encrypted مستقل، restore drill، RPO 24h/RTO 4h پیشنهادی، API p95 هدف 300ms برای read در بار تعریف‌شده، نه تضمین. CI شامل dotnet restore/build/test برای بک‌اند، lint/typecheck برای فرانت‌اند و unit/integration/contract/security/e2e → staging → approval → prod؛ EF Core migration backward-compatible با script بازبینی‌شده در مرحله deploy، بدون اجرای خودکار migration هنگام startup در production؛ rollback runbook برای IIS، برنامه و دیتابیس. Kubernetes فقط نیاز اثبات‌شده.

## ۱۶. تست و پذیرش
Unit state machine، permissions، money، metrics؛ integration با SQL Server/Redis/storage واقعی؛ تست handlerهای CQRS و pipelineهای Mediator و کنترل جهت وابستگی لایه‌های Clean Architecture؛ Playwright مسیر کامل ناشر؛ visual regression RTL؛ axe accessibility؛ load test upload/analytics؛ fixture APK و Windows بی‌خطر با حقوق توزیع. سناریوهای اجباری: onboarding و OTP expiry؛ tenant A/B برای هر endpoint؛ invite/revoke/last owner؛ draft conflict؛ upload resume/hash mismatch؛ scan timeout و signer mismatch؛ review رد/اصلاح/تأیید؛ public catalog پس از publish و revoke؛ staged rollout؛ خرید/تکرار callback/refund؛ concurrent payout و ledger balance؛ campaign budget race؛ API key scope/revoke؛ webhook signature/replay/SSRF؛ review reply sanitization؛ ticket attachment ACL؛ AI isolation؛ export CSV injection؛ mobile RTL/keyboard؛ backup restore. پوشش منطق حساس هدف 85% با سناریوهای واقعی. هیچ تست skipped را pass حساب نکن. گزارش command/exit code/artifact.

## ۱۷. فازهای اجرایی و gates
| فاز | خروجی قابل پذیرش |
|---|---|
| D00 | inventory repo، ADR، route map، design manifest، backlog و محیط local بالا |
| D01 | shell RTL، shared tokens، auth/tenant/RBAC، onboarding و KYC mock مشخص |
| D02 | apps CRUD، listing/media، wizard draft و preview واقعی |
| D03 | upload/scan/review/admin integration، Android publish و revoke end-to-end |
| D04 | Windows ingestion و compatibility، releases/rollout، catalog sync |
| D05 | analytics/events/exports، reviews و quality با consent |
| D06 | billing/ledger/payout/invoice/SDK sandbox، reconciliation tests |
| D07 | campaigns/budget/ads moderation و storefront integration |
| D08 | team/contracts/API keys/webhooks/docs، support/notifications |
| D09 | AI scoped، settings/audit، responsive/accessibility/visual polish |
| D10 | security review/load/restore، staging با adapters واقعی پس از تأیید |
| D11 | pilot ناشران، اصلاحات، legal/financial/signing gates و release approval |
هر فاز: migration، seed، docs، test، screenshot، STATUS و commit منطقی؛ توقف در blocker واقعی و ادامه کار مستقل ممکن. Definition of Done: UI واقعی، API typed، DB persisted، authorization، validation، loading/error، audit در عملیات حساس، تست مثبت/منفی، docs و build موفق. انتشار عمومی فقط پس از تأیید مالک، سرویس واقعی، قرارداد، امنیت، backup و runbook. هیچ داده demo در prod.

## ۱۸. تحویل نهایی و تصمیم‌های باز
تحویل source، lockfiles، migrations، .env.example، Compose، OpenAPI، SDK sample، design tokens، route screenshots، test reports، SBOM، threat model، ADR، runbooks، deployment guide، backup/restore، STATUS و known issues. تصمیم‌های باز: دامنه و ثبت برند، Figma واقعی، درگاه/پیامک/KYC/AI/CDN، نرخ کارمزد و مالیات، سیاست فایل unsigned، سقف بودجه، SLA، قراردادها و retention. تا تأیید، sandbox و feature flags. کلاینت موبایل iOS همراه Android در محدوده محصول است؛ اشتراک طراحی Application به معنی یکسان بودن روش نصب و توزیع فایل‌های Android/Windows روی iOS نیست. ابتدا D00 و سپس D01 را اجرا کن؛ فقط برنامه‌ریزی نکن.
